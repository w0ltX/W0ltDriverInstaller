using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text.Json;
using W0ltDriverInstaller.Models;

namespace W0ltDriverInstaller.Services;

public sealed class RestoreService(ProcessRunner processRunner, LocalizationService localization)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private readonly ProcessRunner _processRunner = processRunner;
    private readonly LocalizationService _localization = localization;

    public async Task<LoadedBackup> LoadAsync(string sourcePath, CancellationToken token)
    {
        var source = Path.GetFullPath(sourcePath);
        string? temporary = null;
        try
        {
            string root;
            if (File.Exists(source) && string.Equals(Path.GetExtension(source), ".zip", StringComparison.OrdinalIgnoreCase))
            {
                temporary = Path.Combine(Path.GetTempPath(), "W0ltDriverInstaller", "restore_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(temporary);
                await ExtractZipSafelyAsync(source, temporary, token);
                root = temporary;
            }
            else if (Directory.Exists(source))
            {
                root = source;
            }
            else
            {
                throw new FileNotFoundException(_localization.Format("backup_missing", source), source);
            }

            var manifestPath = Path.Combine(root, "manifest.json");
            if (!File.Exists(manifestPath))
                throw new InvalidDataException(_localization.Get("manifest_missing"));
            await using var stream = File.OpenRead(manifestPath);
            var manifest = await JsonSerializer.DeserializeAsync<BackupManifest>(stream, JsonOptions, token)
                ?? throw new InvalidDataException(_localization.Get("manifest_invalid"));
            if (manifest.IncludedModules is null || manifest.IncludedModules.Count == 0)
                throw new InvalidDataException(_localization.Get("modules_missing"));
            return new LoadedBackup(root, source, manifest, temporary);
        }
        catch
        {
            if (temporary is not null)
                TryDeleteDirectory(temporary);
            throw;
        }
    }

    public async Task<RestoreResult> RestoreAsync(LoadedBackup backup, RestoreOptions options,
        Action<string, string>? log, CancellationToken token)
    {
        var restored = 0;
        var failed = 0;
        var skipped = 0;
        try
        {
            token.ThrowIfCancellationRequested();
            if (options.RestoreDrivers && backup.Manifest.IncludedModules.Contains("Drivers", StringComparer.OrdinalIgnoreCase))
            {
                var driverRoot = Path.Combine(backup.RootPath, "Drivers");
                var hasDriverInf = false;
                if (Directory.Exists(driverRoot))
                {
                    foreach (var _ in Directory.EnumerateFiles(driverRoot, "*.inf", SearchOption.AllDirectories))
                    {
                        token.ThrowIfCancellationRequested();
                        hasDriverInf = true;
                        break;
                    }
                }
                if (hasDriverInf)
                {
                    log?.Invoke(_localization.Get("installing_drivers"), "highlight");
                    var result = await _processRunner.RunAsync("pnputil.exe",
                        ["/add-driver", Path.Combine(driverRoot, "*.inf"), "/subdirs", "/install"],
                        (line, error) =>
                        {
                            log?.Invoke(line, error ? "error" : "info");
                            if (line.Contains("successfully installed", StringComparison.OrdinalIgnoreCase)) Interlocked.Increment(ref restored);
                            else if (line.Contains("already exists", StringComparison.OrdinalIgnoreCase)) Interlocked.Increment(ref skipped);
                            else if (line.Contains("failed", StringComparison.OrdinalIgnoreCase)) Interlocked.Increment(ref failed);
                        }, token);
                    if (!result.Success) failed++;
                }
                else log?.Invoke(_localization.Get("no_driver_infs"), "warning");
            }

            if (options.RestoreNetwork && backup.Manifest.IncludedModules.Contains("Network", StringComparer.OrdinalIgnoreCase))
            {
                var wifiRoot = Path.Combine(backup.RootPath, "Network", "WiFi");
                if (Directory.Exists(wifiRoot))
                {
                    foreach (var xml in Directory.EnumerateFiles(wifiRoot, "*.xml", SearchOption.TopDirectoryOnly))
                    {
                        token.ThrowIfCancellationRequested();
                        var result = await _processRunner.RunAsync("netsh.exe",
                            ["wlan", "add", "profile", $"filename={xml}"],
                            (line, error) => log?.Invoke(line, error ? "error" : "info"), token);
                        if (result.Success) restored++; else failed++;
                    }
                }
            }

            if (options.RestoreUserData && backup.Manifest.IncludedModules.Contains("UserData", StringComparer.OrdinalIgnoreCase))
            {
                foreach (var fileRoot in backup.Manifest.FileRoots)
                {
                    token.ThrowIfCancellationRequested();
                    var sourceRoot = SafeCombine(backup.RootPath, fileRoot.BackupPath);
                    if (!Directory.Exists(sourceRoot)) { failed++; continue; }
                    EnsureNoReparsePoints(backup.RootPath, sourceRoot);
                    var destinationRoot = EnsureSafeRestoreRoot(fileRoot.SourcePath);
                    foreach (var sourceFile in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
                    {
                        token.ThrowIfCancellationRequested();
                        var relative = Path.GetRelativePath(sourceRoot, sourceFile);
                        var destination = Path.GetFullPath(Path.Combine(destinationRoot, relative));
                        if (!IsWithin(destinationRoot, destination))
                            throw new InvalidDataException(_localization.Get("restore_file_root_escape"));
                        try
                        {
                            EnsureNoReparsePoints(destinationRoot, Path.GetDirectoryName(destination)!);
                            try
                            {
                                if ((File.GetAttributes(destination) & FileAttributes.ReparsePoint) != 0)
                                    throw new IOException(_localization.Get("reparse_file_blocked"));
                            }
                            catch (FileNotFoundException) { }
                            catch (DirectoryNotFoundException) { }
                            if (File.Exists(destination))
                            {
                                switch (options.ConflictPolicy)
                                {
                                    case FileConflictPolicy.SkipExisting:
                                        skipped++;
                                        continue;
                                    case FileConflictPolicy.KeepBoth:
                                        destination = GetNonConflictingName(destination);
                                        break;
                                    case FileConflictPolicy.Overwrite:
                                        break;
                                    default:
                                        throw new ArgumentOutOfRangeException(nameof(options.ConflictPolicy));
                                }
                            }
                            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                            await CopyFileAsync(sourceFile, destination, token);
                            restored++;
                        }
                        catch (IOException ex) { failed++; log?.Invoke(_localization.Format("could_not_restore", relative, ex.Message), "error"); }
                        catch (UnauthorizedAccessException ex) { failed++; log?.Invoke(_localization.Format("could_not_restore", relative, ex.Message), "error"); }
                    }
                }
            }

            if (options.RestoreSystemProfile && backup.Manifest.IncludedModules.Contains("SystemProfile", StringComparer.OrdinalIgnoreCase))
            {
                var systemDir = Path.Combine(backup.RootPath, "System");
                var wallpaper = Directory.Exists(systemDir)
                    ? Directory.EnumerateFiles(systemDir, "wallpaper.*", SearchOption.TopDirectoryOnly).FirstOrDefault()
                    : null;
                if (wallpaper is not null)
                {
                    var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
                    if (string.IsNullOrWhiteSpace(pictures)) pictures = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    var destination = Path.Combine(pictures, "W0ltDriverInstaller", Path.GetFileName(wallpaper));
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    await CopyFileAsync(wallpaper, destination, token);
                    if (SetWallpaper(destination, 0x01 | 0x02))
                    {
                        restored++;
                        log?.Invoke(_localization.Get("wallpaper_restored"), "success");
                    }
                    else
                    {
                        failed++;
                        log?.Invoke(_localization.Get("wallpaper_apply_failed"), "warning");
                    }
                }
                log?.Invoke(_localization.Get("system_info_not_applied"), "info");
            }
            return new RestoreResult(restored, skipped, failed);
        }
        finally
        {
            backup.Dispose();
        }
    }

    private async Task ExtractZipSafelyAsync(string archive, string destination, CancellationToken token)
    {
        await Task.Run(() =>
        {
            using var zip = ZipFile.OpenRead(archive);
            var root = Path.GetFullPath(destination);
            long uncompressedBytes = 0;
            foreach (var entry in zip.Entries)
                uncompressedBytes = checked(uncompressedBytes + entry.Length);
            var available = new DriveInfo(Path.GetPathRoot(root)!).AvailableFreeSpace;
            const long reserveBytes = 256L * 1024 * 1024;
            if (uncompressedBytes > Math.Max(0, available - reserveBytes))
                throw new IOException(_localization.Get("unpack_space_error"));

            foreach (var entry in zip.Entries)
            {
                token.ThrowIfCancellationRequested();
                var target = Path.GetFullPath(Path.Combine(root, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
                if (!IsWithin(root, target))
                    throw new InvalidDataException(_localization.Format("archive_path_error", entry.FullName));
                // Reject Unix symlink entries and Windows reparse-point metadata.
                if (((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000 ||
                    (entry.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException(_localization.Format("archive_link_error", entry.FullName));
                if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
                {
                    Directory.CreateDirectory(target);
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                using var input = entry.Open();
                using var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                var buffer = new byte[81920];
                long copied = 0;
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    token.ThrowIfCancellationRequested();
                    copied = checked(copied + read);
                    if (copied > entry.Length)
                        throw new InvalidDataException(_localization.Format("archive_size_error", entry.FullName));
                    output.Write(buffer, 0, read);
                }
                if (copied != entry.Length)
                    throw new InvalidDataException(_localization.Format("archive_size_error", entry.FullName));
            }
        }, token);
    }

    private string SafeCombine(string root, string relative)
    {
        var result = Path.GetFullPath(Path.Combine(root, relative));
        if (!IsWithin(root, result))
            throw new InvalidDataException(_localization.Get("manifest_path_invalid"));
        return result;
    }

    private static bool IsWithin(string root, string candidate)
    {
        var normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        return Path.GetFullPath(candidate).StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
    }

    private static string GetNonConflictingName(string path)
    {
        var directory = Path.GetDirectoryName(path)!;
        var name = Path.GetFileNameWithoutExtension(path);
        var extension = Path.GetExtension(path);
        for (var index = 1; ; index++)
        {
            var candidate = Path.Combine(directory, $"{name} ({index}){extension}");
            if (!File.Exists(candidate)) return candidate;
        }
    }

    private string EnsureSafeRestoreRoot(string path)
    {
        var destination = Path.GetFullPath(path);
        if (string.Equals(destination.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                Path.GetPathRoot(destination)?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(_localization.Get("drive_root_restore_blocked"));
        var protectedRoots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
        }.Where(value => !string.IsNullOrWhiteSpace(value)).Select(Path.GetFullPath);
        if (protectedRoots.Any(root => IsSameOrWithin(root, destination) || IsSameOrWithin(destination, root)))
            throw new InvalidDataException(_localization.Get("protected_restore_blocked"));
        EnsureNoReparsePoints(Path.GetPathRoot(destination)!, destination);
        return destination;
    }

    private void EnsureNoReparsePoints(string root, string target)
    {
        var fullRoot = Path.GetFullPath(root);
        var fullTarget = Path.GetFullPath(target);
        if (!IsSameOrWithin(fullRoot, fullTarget))
            throw new InvalidDataException(_localization.Get("restore_path_escape"));
        var relative = Path.GetRelativePath(fullRoot, fullTarget);
        var current = fullRoot;
        if (Directory.Exists(current) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
            throw new IOException(_localization.Get("reparse_restore_blocked"));
        foreach (var segment in relative.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                     StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if (Directory.Exists(current) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                throw new IOException(_localization.Get("reparse_restore_blocked"));
        }
    }

    private static bool IsSameOrWithin(string root, string candidate)
    {
        var fullRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var fullCandidate = Path.GetFullPath(candidate);
        return fullCandidate.Equals(fullRoot, StringComparison.OrdinalIgnoreCase) ||
               fullCandidate.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
               fullCandidate.StartsWith(fullRoot + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task CopyFileAsync(string source, string destination, CancellationToken token)
    {
        await using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read,
            81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None,
            81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await input.CopyToAsync(output, token);
    }

    private static void TryDeleteDirectory(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SystemParametersInfo(uint action, uint parameter, string value, uint flags);

    private static bool SetWallpaper(string path, uint flags) =>
        SystemParametersInfo(0x0014, 0, path, flags);
}

public sealed class LoadedBackup(string rootPath, string sourcePath, BackupManifest manifest, string? temporaryPath) : IDisposable
{
    public string RootPath { get; } = rootPath;
    public string SourcePath { get; } = sourcePath;
    public BackupManifest Manifest { get; } = manifest;

    public void Dispose()
    {
        if (temporaryPath is null || !Directory.Exists(temporaryPath)) return;
        try { Directory.Delete(temporaryPath, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

public sealed record RestoreResult(int RestoredItems, int SkippedItems, int FailedItems);
