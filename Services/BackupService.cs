using System.IO.Compression;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.Win32;
using W0ltDriverInstaller.Models;

namespace W0ltDriverInstaller.Services;

public sealed class BackupService(ProcessRunner processRunner, LocalizationService localization)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly string[] TemporaryNames = [".tmp", ".log", "cache", "temp", "$recycle.bin"];
    private readonly ProcessRunner _processRunner = processRunner;
    private readonly LocalizationService _localization = localization;

    public Task<BackupEstimate> EstimateAsync(BackupOptions options, CancellationToken token) =>
        Task.Run(() => EstimateCore(options, token), token);

    private static BackupEstimate EstimateCore(BackupOptions options, CancellationToken token)
    {
        long bytes = 4096;
        long files = 0;
        var approximate = false;

        if (options.IncludeDrivers)
        {
            approximate = true;
            var driverStore = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                "System32", "DriverStore", "FileRepository");
            var measurement = MeasureDirectory(driverStore, token);
            bytes = checked(bytes + measurement.Bytes + 32 * 1024);
            files = checked(files + measurement.Files + 1); // drivers_manifest.json
        }

        if (options.IncludeNetwork)
        {
            approximate = true;
            var wifiProfiles = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "Microsoft", "Wlansvc", "Profiles", "Interfaces");
            var measurement = MeasureDirectory(wifiProfiles, token, "*.xml");
            bytes = checked(bytes + measurement.Bytes + 64 * 1024);
            files = checked(files + measurement.Files + 1); // network_config.json
        }

        if (options.IncludeUserData)
        {
            foreach (var root in options.UserFolders.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                token.ThrowIfCancellationRequested();
                foreach (var file in EnumerateFiles(root, options, token, options.DestinationPath))
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        bytes = checked(bytes + new FileInfo(file).Length);
                        files++;
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    catch (OverflowException) { }
                }
            }
        }

        if (options.IncludeSystemProfile)
        {
            approximate = true;
            var apps = ReadInstalledApps(token);
            bytes = checked(bytes + JsonSerializer.SerializeToUtf8Bytes(apps, JsonOptions).Length);
            bytes = checked(bytes + Encoding.UTF8.GetByteCount(
                string.Join(Environment.NewLine, apps.Select(app => $"{app.Name}\t{app.Version}\t{app.Publisher}"))));
            bytes = checked(bytes + 64 * 1024); // power plan command output and metadata
            files += 3; // installed_apps.json, installed_apps.txt, power_plans.txt
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop");
                var wallpaper = key?.GetValue("WallPaper") as string;
                if (!string.IsNullOrWhiteSpace(wallpaper) && File.Exists(wallpaper))
                {
                    bytes = checked(bytes + new FileInfo(wallpaper).Length);
                    files++;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
        }

        files++;
        return new BackupEstimate(bytes, files, approximate);
    }

    private static DirectoryMeasurement MeasureDirectory(string root, CancellationToken token, string pattern = "*")
    {
        long bytes = 0;
        long files = 0;
        if (!Directory.Exists(root)) return new DirectoryMeasurement(bytes, files);
        var directories = new Stack<string>();
        directories.Push(root);
        while (directories.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            var current = directories.Pop();
            try
            {
                foreach (var directory in Directory.EnumerateDirectories(current))
                {
                    try
                    {
                        if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0)
                            directories.Push(directory);
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                foreach (var file in Directory.EnumerateFiles(current, pattern))
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) continue;
                        bytes = checked(bytes + new FileInfo(file).Length);
                        files++;
                    }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    catch (OverflowException) { }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return new DirectoryMeasurement(bytes, files);
    }

    public async Task<BackupResult> CreateAsync(BackupOptions options, Action<string, string>? log,
        IProgress<BackupProgress>? progress, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(options.DestinationPath))
            throw new ArgumentException(_localization.Get("backup_destination_required"), nameof(options));
        if (!options.IncludeDrivers && !options.IncludeNetwork && !options.IncludeUserData && !options.IncludeSystemProfile)
            throw new ArgumentException(_localization.Get("backup_module_required"), nameof(options));

        var target = Path.GetFullPath(options.DestinationPath);
        var backupRoot = options.IsCompressed
            ? Path.Combine(Path.GetTempPath(), "W0ltDriverInstaller", Guid.NewGuid().ToString("N"))
            : CreateUniqueBackupPath(target);
        Directory.CreateDirectory(backupRoot);
        var rootCreated = true;

        var manifest = new BackupManifest { IsCompressed = options.IsCompressed };
        var skipped = 0;
        long completedFiles = 0;
        var counter = new ProgressCounter(progress);
        try
        {
            if (options.IncludeDrivers)
            {
                manifest.IncludedModules.Add("Drivers");
                var dir = Path.Combine(backupRoot, "Drivers");
                Directory.CreateDirectory(dir);
                log?.Invoke(_localization.Get("exporting_drivers"), "highlight");
                var reportedDriverFailures = 0;
                var exportResult = await _processRunner.RunAsync("pnputil.exe",
                    ["/export-driver", "*", dir], (line, error) =>
                    {
                        if (line.Contains("failed", StringComparison.OrdinalIgnoreCase) ||
                            line.Contains("unsigned", StringComparison.OrdinalIgnoreCase) ||
                            line.Contains("error", StringComparison.OrdinalIgnoreCase))
                            Interlocked.Increment(ref reportedDriverFailures);
                        log?.Invoke(line, error ? "error" : "info");
                    }, token);
                if (!exportResult.Success)
                {
                    log?.Invoke(_localization.Format("driver_export_exit", exportResult.ExitCode), "warning");
                }
                var driverFiles = new List<string>();
                foreach (var inf in Directory.EnumerateFiles(dir, "*.inf", SearchOption.AllDirectories))
                {
                    token.ThrowIfCancellationRequested();
                    driverFiles.Add(inf);
                }
                foreach (var inf in driverFiles)
                {
                    token.ThrowIfCancellationRequested();
                    try { manifest.Drivers.Add(ParseInf(inf)); }
                    catch (IOException ex) { skipped++; log?.Invoke(_localization.Format("skipped_inf", ex.Message), "warning"); }
                    catch (UnauthorizedAccessException ex) { skipped++; log?.Invoke(_localization.Format("skipped_inf", ex.Message), "warning"); }
                }
                skipped += reportedDriverFailures;
                manifest.DriverCount = manifest.Drivers.Count;
                await WriteJsonAsync(Path.Combine(backupRoot, "drivers_manifest.json"), manifest.Drivers, token);
                completedFiles = MeasureDirectory(backupRoot, token).Files;
                counter.Report(completedFiles, _localization.Get("exporting_drivers"));
            }

            if (options.IncludeNetwork)
            {
                manifest.IncludedModules.Add("Network");
                var wifiDir = Path.Combine(backupRoot, "Network", "WiFi");
                Directory.CreateDirectory(wifiDir);
                log?.Invoke(_localization.Get("exporting_wifi"), "highlight");
                var wifiResult = await _processRunner.RunAsync("netsh.exe",
                    ["wlan", "export", "profile", $"folder={wifiDir}"],
                    (line, error) => log?.Invoke(line, error ? "error" : "info"), token);
                if (!wifiResult.Success)
                    log?.Invoke(_localization.Format("wifi_export_exit", wifiResult.ExitCode), "warning");
                manifest.WifiProfileCount = 0;
                if (Directory.Exists(wifiDir))
                {
                    foreach (var profile in Directory.EnumerateFiles(wifiDir, "*.xml", SearchOption.TopDirectoryOnly))
                    {
                        token.ThrowIfCancellationRequested();
                        try
                        {
                            if (HasOnlyProtectedWifiKeys(profile))
                            {
                                manifest.WifiProfileCount++;
                                continue;
                            }
                            File.Delete(profile);
                            skipped++;
                            log?.Invoke(_localization.Get("wifi_profile_unsafe"), "warning");
                        }
                        catch (System.Xml.XmlException ex)
                        {
                            File.Delete(profile);
                            skipped++;
                            log?.Invoke(_localization.Format("skipped_file", ex.Message), "warning");
                        }
                    }
                }
                manifest.NetworkAdapters = GetNetworkAdapters(token);
                await WriteJsonAsync(Path.Combine(backupRoot, "network_config.json"), manifest.NetworkAdapters, token);
                completedFiles = MeasureDirectory(backupRoot, token).Files;
                counter.Report(completedFiles, _localization.Get("exporting_wifi"));
            }

            if (options.IncludeUserData)
            {
                manifest.IncludedModules.Add("UserData");
                var dataDir = Path.Combine(backupRoot, "UserData");
                Directory.CreateDirectory(dataDir);
                var index = 0;
                foreach (var source in options.UserFolders.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    token.ThrowIfCancellationRequested();
                    var label = $"{index++:00}_{SanitizeName(new DirectoryInfo(source).Name)}";
                    var backupPath = Path.Combine(dataDir, label);
                    Directory.CreateDirectory(backupPath);
                    manifest.FileRoots.Add(new FileRootInfo
                    {
                        SourcePath = Path.GetFullPath(source),
                        BackupPath = Path.GetRelativePath(backupRoot, backupPath)
                    });
                    foreach (var file in EnumerateFiles(source, options, token, target, backupRoot))
                    {
                        token.ThrowIfCancellationRequested();
                        try
                        {
                            var relative = Path.GetRelativePath(source, file);
                            var destination = Path.Combine(backupPath, relative);
                            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                            await CopyFileAsync(file, destination, token);
                            manifest.TotalSizeBytes += new FileInfo(destination).Length;
                            completedFiles++;
                            counter.Report(completedFiles, _localization.Get("copying_files"));
                        }
                        catch (IOException ex) { skipped++; log?.Invoke(_localization.Format("skipped_file", ex.Message), "warning"); }
                        catch (UnauthorizedAccessException ex) { skipped++; log?.Invoke(_localization.Format("skipped_file", ex.Message), "warning"); }
                    }
                }
            }

            if (options.IncludeSystemProfile)
            {
                manifest.IncludedModules.Add("SystemProfile");
                await CaptureSystemProfileAsync(backupRoot, manifest, log, token);
            }

            var staged = MeasureDirectory(backupRoot, token);
            manifest.TotalFileCount = staged.Files + 1;
            manifest.TotalSizeBytes = staged.Bytes;
            counter.Report(manifest.TotalFileCount, _localization.Get("finalizing_backup"));
            for (var attempt = 0; attempt < 3; attempt++)
            {
                var manifestSize = JsonSerializer.SerializeToUtf8Bytes(manifest, JsonOptions).Length;
                manifest.TotalSizeBytes = checked(staged.Bytes + manifestSize);
            }
            await WriteJsonAsync(Path.Combine(backupRoot, "manifest.json"), manifest, token);

            string finalPath;
            if (options.IsCompressed)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target) ?? Environment.CurrentDirectory);
                if (File.Exists(target))
                    throw new IOException(_localization.Get("archive_exists"));
                await CreateZipAsync(backupRoot, target, token);
                finalPath = target;
                Directory.Delete(backupRoot, recursive: true);
            }
            else
            {
                finalPath = backupRoot;
            }
            log?.Invoke(_localization.Format("backup_saved", finalPath), "success");
            return new BackupResult(finalPath, manifest, skipped);
        }
        catch
        {
            if (rootCreated && Directory.Exists(backupRoot))
            {
                try { Directory.Delete(backupRoot, recursive: true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            throw;
        }
    }

    private async Task CaptureSystemProfileAsync(string root, BackupManifest manifest,
        Action<string, string>? log, CancellationToken token)
    {
        var dir = Path.Combine(root, "System");
        Directory.CreateDirectory(dir);
        manifest.InstalledApps = ReadInstalledApps(token);
        await WriteJsonAsync(Path.Combine(dir, "installed_apps.json"), manifest.InstalledApps, token);
        var appLines = manifest.InstalledApps.Select(a => $"{a.Name}\t{a.Version}\t{a.Publisher}");
        await File.WriteAllLinesAsync(Path.Combine(dir, "installed_apps.txt"), appLines, token);

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop");
            var wallpaper = key?.GetValue("WallPaper") as string;
            if (!string.IsNullOrWhiteSpace(wallpaper) && File.Exists(wallpaper))
                await CopyFileAsync(wallpaper, Path.Combine(dir, "wallpaper" + Path.GetExtension(wallpaper)), token);
        }
        catch (System.Security.SecurityException ex) { log?.Invoke(_localization.Format("wallpaper_unavailable", ex.Message), "warning"); }

        var planLines = new List<string>();
        foreach (var args in new[] { new[] { "/getactivescheme" }, new[] { "/list" } })
        {
            var resultLines = new List<string>();
            var result = await _processRunner.RunAsync("powercfg.exe", args,
                (line, error) => { resultLines.Add(line); log?.Invoke(line, error ? "error" : "info"); }, token);
            planLines.AddRange(resultLines);
            if (!result.Success) log?.Invoke(_localization.Format("powercfg_exit", result.ExitCode), "warning");
        }
        await File.WriteAllLinesAsync(Path.Combine(dir, "power_plans.txt"), planLines, token);

        manifest.Processor = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? Environment.ProcessorCount + " logical processors";
        manifest.InstalledMemoryBytes = GetInstalledMemory();
        var bounds = Screen.PrimaryScreen?.Bounds;
        manifest.DisplayResolution = bounds is null ? "Unavailable" : $"{bounds.Value.Width}x{bounds.Value.Height}";
        var dpi = GetSystemDpi();
        manifest.DisplayScalePercent = (int)Math.Round(dpi * 100d / 96d);
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            manifest.WindowsBuild = $"{key?.GetValue("ProductName")} {key?.GetValue("DisplayVersion")} (build {key?.GetValue("CurrentBuildNumber")})";
        }
        catch (System.Security.SecurityException ex) { log?.Invoke(_localization.Format("windows_build_unavailable", ex.Message), "warning"); }
    }

    private static List<InstalledAppInfo> ReadInstalledApps(CancellationToken token)
    {
        var result = new List<InstalledAppInfo>();
        var locations = new[]
        {
            (Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", RegistryView.Registry64),
            (Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", RegistryView.Registry64),
            (Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", RegistryView.Default)
        };
        foreach (var (hive, path, view) in locations)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive == Registry.LocalMachine ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, view);
                using var uninstall = baseKey.OpenSubKey(path);
                if (uninstall is null) continue;
                foreach (var subName in uninstall.GetSubKeyNames())
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        using var sub = uninstall.OpenSubKey(subName);
                        var name = sub?.GetValue("DisplayName") as string;
                        if (string.IsNullOrWhiteSpace(name)) continue;
                        result.Add(new InstalledAppInfo
                        {
                            Name = name,
                            Version = sub?.GetValue("DisplayVersion") as string ?? string.Empty,
                            Publisher = sub?.GetValue("Publisher") as string ?? string.Empty
                        });
                    }
                    catch (System.Security.SecurityException) { }
                }
            }
            catch (System.Security.SecurityException) { }
        }
        return result.GroupBy(app => app.Name, StringComparer.OrdinalIgnoreCase).Select(group => group.First())
            .OrderBy(app => app.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static List<NetworkAdapterInfo> GetNetworkAdapters(CancellationToken token)
    {
        var adapters = new List<NetworkAdapterInfo>();
        foreach (var item in NetworkInterface.GetAllNetworkInterfaces().Where(item => item.OperationalStatus == OperationalStatus.Up))
        {
            token.ThrowIfCancellationRequested();
            var props = item.GetIPProperties();
            adapters.Add(new NetworkAdapterInfo
            {
                Name = item.Name,
                Description = item.Description,
                Type = item.NetworkInterfaceType.ToString(),
                Status = item.OperationalStatus.ToString(),
                Addresses = props.UnicastAddresses.Select(address =>
                    address.Address.AddressFamily == AddressFamily.InterNetworkV6
                        ? $"{address.Address}/{address.PrefixLength}"
                        : $"{address.Address}/{address.IPv4Mask}").ToList(),
                Gateways = props.GatewayAddresses.Select(gateway => gateway.Address.ToString()).ToList(),
                DnsServers = props.DnsAddresses.Select(address => address.ToString()).ToList()
            });
        }
        return adapters;
    }

    private static DriverInfo ParseInf(string path)
    {
        var lines = File.ReadAllLines(path);
        var info = new DriverInfo { InfFile = Path.GetFileName(path) };
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("Class=", StringComparison.OrdinalIgnoreCase))
                info.Class = Unquote(trimmed[6..]);
            else if (trimmed.StartsWith("Provider=", StringComparison.OrdinalIgnoreCase))
                info.Provider = Unquote(trimmed[9..]);
            else if (trimmed.StartsWith("DriverVer=", StringComparison.OrdinalIgnoreCase))
            {
                var value = Unquote(trimmed[10..]);
                var parts = value.Split(',', 2);
                info.Date = parts.ElementAtOrDefault(0)?.Trim() ?? string.Empty;
                info.DriverVer = parts.ElementAtOrDefault(1)?.Trim() ?? string.Empty;
            }
            else if (trimmed.Contains("HardwareID", StringComparison.OrdinalIgnoreCase) || trimmed.Contains("AddReg", StringComparison.OrdinalIgnoreCase))
            {
                var hardware = trimmed.Split('=', 2).ElementAtOrDefault(1)?.Trim();
                if (!string.IsNullOrWhiteSpace(hardware) && hardware.Contains('\\'))
                    info.HardwareIds.Add(Unquote(hardware));
            }
            else if (trimmed.Contains('\\') &&
                     new[] { "PCI\\", "USB\\", "ACPI\\", "HID\\", "ROOT\\", "SWD\\", "BTH\\", "SCSI\\", "USBSTOR\\" }
                         .Any(prefix => trimmed.Contains(prefix, StringComparison.OrdinalIgnoreCase)))
            {
                var ids = trimmed.Split('=', 2).Last().Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                foreach (var id in ids.Where(id => id.Contains('\\')))
                    info.HardwareIds.Add(Unquote(id));
            }
        }
        info.HardwareIds = info.HardwareIds.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return info;
    }

    private static string Unquote(string value) => value.Trim().Trim('"');

    private static bool HasOnlyProtectedWifiKeys(string profilePath)
    {
        var document = XDocument.Load(profilePath, LoadOptions.None);
        foreach (var sharedKey in document.Descendants().Where(element => element.Name.LocalName == "sharedKey"))
        {
            var keyMaterial = sharedKey.Elements().FirstOrDefault(element => element.Name.LocalName == "keyMaterial");
            if (keyMaterial is null || string.IsNullOrWhiteSpace(keyMaterial.Value)) continue;
            var protectedValue = sharedKey.Elements().FirstOrDefault(element => element.Name.LocalName == "protected")?.Value;
            if (!string.Equals(protectedValue?.Trim(), "true", StringComparison.OrdinalIgnoreCase))
                return false;
        }
        return true;
    }

    private static IEnumerable<string> EnumerateFiles(string root, BackupOptions options, CancellationToken token,
        string? excludedPath = null, string? secondaryExcludedPath = null)
    {
        var pending = new Stack<string>();
        pending.Push(root);
        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            string current;
            try { current = pending.Pop(); }
            catch (InvalidOperationException) { yield break; }

            IEnumerable<string> dirs;
            try { dirs = Directory.EnumerateDirectories(current).ToArray(); }
            catch (UnauthorizedAccessException) { continue; }
            catch (IOException) { continue; }
            foreach (var dir in dirs)
            {
                if (IsExcluded(dir, excludedPath, secondaryExcludedPath)) continue;
                if (options.ExcludeTemporaryFiles && IsTemporary(dir)) continue;
                try { if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) continue; }
                catch (IOException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                pending.Push(dir);
            }

            IEnumerable<string> files;
            try { files = Directory.EnumerateFiles(current).ToArray(); }
            catch (UnauthorizedAccessException) { continue; }
            catch (IOException) { continue; }
            foreach (var file in files)
            {
                if (IsExcluded(file, excludedPath, secondaryExcludedPath)) continue;
                if (options.ExcludeTemporaryFiles && IsTemporary(file)) continue;
                try { if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) continue; }
                catch (IOException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                if (options.SkipLargeFiles)
                {
                    try { if (new FileInfo(file).Length > 100L * 1024 * 1024) continue; }
                    catch (IOException) { continue; }
                    catch (UnauthorizedAccessException) { continue; }
                }
                yield return file;
            }
        }
    }

    private static bool IsTemporary(string path)
    {
        var name = Path.GetFileName(path);
        return TemporaryNames.Any(value => value.StartsWith('.') ? name.EndsWith(value, StringComparison.OrdinalIgnoreCase)
            : name.Contains(value, StringComparison.OrdinalIgnoreCase));
    }

    private static string SanitizeName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        return string.Concat(name.Select(character => invalid.Contains(character) ? '_' : character));
    }

    private static string CreateUniqueBackupPath(string destination)
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var candidate = Path.Combine(destination, $"W0ltBackup_{timestamp}");
        for (var index = 1; Directory.Exists(candidate) || File.Exists(candidate); index++)
            candidate = Path.Combine(destination, $"W0ltBackup_{timestamp}_{index}");
        return candidate;
    }

    private static bool IsSameOrWithin(string parent, string candidate)
    {
        var fullParent = Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var fullCandidate = Path.GetFullPath(candidate);
        return fullCandidate.Equals(fullParent, StringComparison.OrdinalIgnoreCase) ||
               fullCandidate.StartsWith(fullParent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
               fullCandidate.StartsWith(fullParent + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsExcluded(string candidate, string? first, string? second) =>
        (!string.IsNullOrWhiteSpace(first) && IsSameOrWithin(first, candidate)) ||
        (!string.IsNullOrWhiteSpace(second) && IsSameOrWithin(second, candidate));

    private static async Task CopyFileAsync(string source, string destination, CancellationToken token)
    {
        await using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read,
            81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await using var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None,
            81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await input.CopyToAsync(output, token);
    }

    private static async Task CreateZipAsync(string sourceRoot, string archivePath, CancellationToken token)
    {
        FileStream? output = null;
        var completed = false;
        try
        {
            output = new FileStream(archivePath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None,
                81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
            using (var archive = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var file in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
                {
                    token.ThrowIfCancellationRequested();
                    var relative = Path.GetRelativePath(sourceRoot, file).Replace(Path.DirectorySeparatorChar, '/');
                    var entry = archive.CreateEntry(relative, CompressionLevel.Optimal);
                    await using var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read,
                        81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
                    await using var entryStream = entry.Open();
                    await input.CopyToAsync(entryStream, token);
                }
            }
            await output.FlushAsync(token);
            completed = true;
        }
        finally
        {
            if (output is not null)
            {
                await output.DisposeAsync();
                if (!completed)
                {
                    try { File.Delete(archivePath); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
        }
    }

    private static async Task WriteJsonAsync<T>(string path, T data, CancellationToken token) =>
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(data, JsonOptions), token);

    private static long GetInstalledMemory()
    {
        try
        {
            var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
            return GlobalMemoryStatusEx(ref status) ? checked((long)status.TotalPhys) : 0;
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or OverflowException)
        {
            return 0;
        }
    }

    private static uint GetSystemDpi()
    {
        try { return GetDpiForSystem(); }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { return 96; }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys, AvailPhys, TotalPageFile, AvailPageFile, TotalVirtual, AvailVirtual, AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus buffer);

    [DllImport("user32.dll")]
    private static extern uint GetDpiForSystem();

    private sealed class ProgressCounter(IProgress<BackupProgress>? progress)
    {
        public void Report(long files, string status) => progress?.Report(new BackupProgress(files, status));
    }
}

public sealed record BackupEstimate(long Bytes, long Files, bool IsApproximate);
internal sealed record DirectoryMeasurement(long Bytes, long Files);
public sealed record BackupProgress(long CompletedFiles, string Status);
public sealed record BackupResult(string Path, BackupManifest Manifest, int SkippedItems);
