using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text.Json;
using W0ltDriverInstaller.Models;
using W0ltDriverInstaller.Services;

namespace W0ltDriverInstaller;

public partial class MainForm : Form
{
    private static readonly Color BackgroundColor = ColorTranslator.FromHtml("#0F1115");
    private static readonly Color SidebarColor = ColorTranslator.FromHtml("#161920");
    private static readonly Color SurfaceColor = ColorTranslator.FromHtml("#1D212A");
    private static readonly Color BorderColor = ColorTranslator.FromHtml("#2B313E");
    private static readonly Color AccentColor = ColorTranslator.FromHtml("#F5C518");
    private static readonly Color TextColor = ColorTranslator.FromHtml("#F3F4F6");
    private static readonly Color MutedColor = ColorTranslator.FromHtml("#9CA3AF");
    private static readonly Color ErrorColor = ColorTranslator.FromHtml("#EF4444");
    private static readonly Color SuccessColor = ColorTranslator.FromHtml("#22C55E");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly LocalizationService _localization;
    private readonly BackupService _backupService;
    private readonly RestoreService _restoreService;
    private readonly HistoryService _historyService = new();
    private readonly Dictionary<string, List<Control>> _localizedControls = new();
    private CancellationTokenSource? _operationCancellation;
    private CancellationTokenSource? _estimateCancellation;
    private CancellationTokenSource? _loadCancellation;
    private LoadedBackup? _loadedBackup;
    private List<HistoryEntry> _historyEntries = [];
    private string _currentOperation = "Backup";
    private bool _updatingUi;
    private bool _archiveSelecting;
    private bool _saveLogsValue;
    private string _logFilePath = string.Empty;
    private string _settingsFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "W0ltDriverInstaller", "settings.json");
    private DarkTabControlPainter? _tabPainter;
    private DarkProgressBarPainter? _progressBarPainter;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!DesignMode)
        {
            var useDarkMode = 1;
            _ = DwmSetWindowAttribute(Handle, 20, ref useDarkMode, sizeof(int));
        }
    }

    public MainForm() : this(new LocalizationService())
    {
    }

    public MainForm(LocalizationService localization)
    {
        _localization = localization;
        _backupService = new BackupService(new ProcessRunner(localization), localization);
        _restoreService = new RestoreService(new ProcessRunner(localization), localization);
        InitializeComponent();
        ConfigureDesignerInterface();
        ConfigureDriverSearchInterface();
        Load += async (_, _) => await LoadSettingsAndHistoryAsync();
        FormClosing += (_, _) =>
        {
            _operationCancellation?.Cancel();
            _estimateCancellation?.Cancel();
            _loadCancellation?.Cancel();
            _loadedBackup?.Dispose();
        };
        _localization.LanguageChanged += (_, _) => ApplyLocalization();
    }

    private void ConfigureDesignerInterface()
    {
        RegisterLocalizedControl("app_title", _headerTitle);
        RegisterLocalizedControl("backup_title", _backupTitle);
        RegisterLocalizedControl("estimated", _estimatedTitle);
        RegisterLocalizedControl("free_space", _freeSpaceTitle);
        RegisterLocalizedControl("selected", _selectedModulesTitle);
        RegisterLocalizedControl("destination", _destinationTitle);
        RegisterLocalizedControl("restore_title", _restoreTitle);
        RegisterLocalizedControl("restore_summary", _restoreSummaryTitle);
        RegisterLocalizedControl("conflict", _conflictTitle);
        RegisterLocalizedControl("language", _languageTitle);
        RegisterLocalizedControl("default_path", _settingsPathTitle);
        RegisterLocalizedControl("save_logs", _settingsLogsTitle);
        RegisterLocalizedControl("save_logs", _saveLogs);
        RegisterLocalizedControl("browse", _destinationBrowseButton);
        RegisterLocalizedControl("browse", _restoreBrowseButton);
        RegisterLocalizedControl("browse", _settingsBrowseButton);
        RegisterLocalizedControl("add_folder", _addFolderButton);
        RegisterLocalizedControl("remove", _removeFolderButton);
        RegisterLocalizedControl("start", _restoreLoadButton);
        RegisterLocalizedControl("refresh", _refreshButton);
        RegisterLocalizedControl("open_location", _historyOpenButton);
        RegisterLocalizedControl("send_to_restore", _historyRestoreButton);
        RegisterLocalizedControl("save_settings", _settingsSaveButton);
        RegisterLocalizedControl("start", _startButton);
        RegisterLocalizedControl("cancel", _cancelButton);
        RegisterLocalizedControl("show_log", _showLogButton);
        RegisterLocalizedControl("drivers", _drivers);
        RegisterLocalizedControl("network", _network);
        RegisterLocalizedControl("userdata", _userData);
        RegisterLocalizedControl("system", _system);
        RegisterLocalizedControl("drivers", _restoreDrivers);
        RegisterLocalizedControl("network", _restoreNetwork);
        RegisterLocalizedControl("userdata", _restoreUserData);
        RegisterLocalizedControl("system", _restoreSystem);
        RegisterLocalizedControl("skip_large", _skipLarge);
        RegisterLocalizedControl("exclude_temp", _excludeTemp);
        RegisterLocalizedControl("folder", _folderMode);
        RegisterLocalizedControl("archive", _archiveMode);

        _tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
        _tabs.DrawItem += DrawTab;
        _historyList.DrawMode = DrawMode.OwnerDrawFixed;
        _historyList.DrawItem += DrawHistoryItem;
        _destination.TextChanged += (_, _) => UpdateEstimate();
        _folderMode.CheckedChanged += (_, _) => { if (_folderMode.Checked) _archiveSelecting = false; UpdateEstimate(); };
        _archiveMode.CheckedChanged += (_, _) => { if (_archiveMode.Checked) _archiveSelecting = true; UpdateEstimate(); };
        _drivers.CheckedChanged += (_, _) => UpdateEstimate();
        _network.CheckedChanged += (_, _) => UpdateEstimate();
        _userData.CheckedChanged += (_, _) => UpdateEstimate();
        _system.CheckedChanged += (_, _) => UpdateEstimate();
        _skipLarge.CheckedChanged += (_, _) => UpdateEstimate();
        _excludeTemp.CheckedChanged += (_, _) => UpdateEstimate();
        _destinationBrowseButton.Click += (_, _) => BrowseDestination();
        _addFolderButton.Click += (_, _) => AddCustomFolder();
        _removeFolderButton.Click += (_, _) =>
        {
            if (_folderList.SelectedIndex >= 0)
                _folderList.Items.RemoveAt(_folderList.SelectedIndex);
            UpdateEstimate();
        };
        _restoreBrowseButton.Click += async (_, _) => await BrowseRestoreSourceAsync();
        _restoreLoadButton.Click += async (_, _) => await LoadRestoreSourceAsync(_restoreSource.Text);
        _historyOpenButton.Click += (_, _) => OpenSelectedHistory();
        _historyRestoreButton.Click += async (_, _) => await SendSelectedHistoryToRestoreAsync();
        _refreshButton.Click += async (_, _) => await RefreshHistoryAsync();
        _settingsBrowseButton.Click += (_, _) => BrowseSettingsPath();
        _settingsSaveButton.Click += async (_, _) => await SaveSettingsAsync();
        _startButton.Click += async (_, _) => await StartCurrentOperationAsync();
        _cancelButton.Click += (_, _) => (_operationCancellation ?? _loadCancellation)?.Cancel();
        _showLogButton.Click += (_, _) => ToggleLogPanel();
        _language.SelectedIndexChanged += (_, _) =>
        {
            if (!_updatingUi && _language.SelectedItem is string value)
                _localization.SetLanguage(value);
        };
        _saveLogs.CheckedChanged += (_, _) => _saveLogsValue = _saveLogs.Checked;

        AddDefaultFolders();
        ApplyLocalization();
        _tabPainter = new DarkTabControlPainter(_tabs, BackgroundColor, SidebarColor, BorderColor);
        _progressBarPainter = new DarkProgressBarPainter(_progressBar, SurfaceColor, BorderColor, AccentColor);
    }

    private static DiskSpaceCheck CheckDiskSpace(BackupOptions options, long estimatedBytes)
    {
        var targetParent = FindExistingParent(options.DestinationPath);
        var targetRoot = Path.GetPathRoot(targetParent)!;
        var targetFree = new DriveInfo(targetRoot).AvailableFreeSpace;
        var targetRequired = estimatedBytes;
        if (options.IsCompressed)
        {
            var tempParent = FindExistingParent(Path.GetTempPath());
            var tempRoot = Path.GetPathRoot(tempParent)!;
            var tempFree = new DriveInfo(tempRoot).AvailableFreeSpace;
            if (string.Equals(targetRoot, tempRoot, StringComparison.OrdinalIgnoreCase))
                targetRequired = checked(estimatedBytes * 2);
            else if (estimatedBytes > tempFree)
                throw new InsufficientSpaceException(estimatedBytes, tempFree);
        }
        if (targetRequired > targetFree)
            throw new InsufficientSpaceException(targetRequired, targetFree);
        return new DiskSpaceCheck(targetRequired, targetFree);
    }

    private void RegisterLocalizedControl(string key, Control control)
    {
        if (!_localizedControls.TryGetValue(key, out var controls))
            _localizedControls[key] = controls = [];
        controls.Add(control);
    }

    private void DrawTab(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var selected = (e.State & DrawItemState.Selected) != 0;
        using var brush = new SolidBrush(selected ? SurfaceColor : SidebarColor);
        e.Graphics.FillRectangle(brush, e.Bounds);
        using var textBrush = new SolidBrush(selected ? AccentColor : MutedColor);
        var text = _tabs.TabPages[e.Index].Text;
        TextRenderer.DrawText(e.Graphics, text, Font, e.Bounds, textBrush.Color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (selected)
            using (var pen = new Pen(AccentColor, 2))
                e.Graphics.DrawLine(pen, e.Bounds.Left + 8, e.Bounds.Bottom - 2, e.Bounds.Right - 8, e.Bounds.Bottom - 2);
    }

    private void ToggleLogPanel()
    {
        _logPanel.Visible = !_logPanel.Visible;
        _bottomPanel.Height = _logPanel.Visible ? 240 : 80;
    }

    private void DrawHistoryItem(object? sender, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0 || e.Index >= _historyList.Items.Count) return;
        var entry = (HistoryEntry)_historyList.Items[e.Index]!;
        var selected = (e.State & DrawItemState.Selected) != 0;
        using var brush = new SolidBrush(selected ? BorderColor : SurfaceColor);
        e.Graphics.FillRectangle(brush, e.Bounds);
        var operation = entry.Operation == "Backup" ? _localization.Get("backup") : _localization.Get("restore");
        var summary = !entry.HasStructuredSummary
            ? entry.Summary
            : entry.Operation == "Backup"
                ? _localization.Format("backup_count_summary", entry.DriverCount, entry.WifiProfileCount)
                : _localization.Format("restore_count_summary", entry.RestoredItems, entry.SkippedItems, entry.FailedItems);
        var line = _localization.Format("history_line", entry.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
            operation, entry.MachineName, summary);
        TextRenderer.DrawText(e.Graphics, line, Font, new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 4, e.Bounds.Width - 16, e.Bounds.Height - 8),
            TextColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.DrawFocusRectangle();
    }

    private void AddDefaultFolders()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var path in new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            Path.Combine(profile, "Downloads"),
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
        }.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase))
            _folderList.Items.Add(path);
    }

    private void AddCustomFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = _localization.Get("select_user_folder"), UseDescriptionForTitle = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (!_folderList.Items.Cast<string>().Contains(dialog.SelectedPath, StringComparer.OrdinalIgnoreCase))
            _folderList.Items.Add(dialog.SelectedPath);
        UpdateEstimate();
    }

    private void BrowseDestination()
    {
        if (_archiveSelecting)
        {
            using var dialog = new SaveFileDialog
            {
                Title = _localization.Get("choose_archive_title"),
                Filter = _localization.Get("zip_filter"),
                FileName = "W0ltDriverBackup.zip",
                AddExtension = true
            };
            if (dialog.ShowDialog(this) == DialogResult.OK) _destination.Text = dialog.FileName;
        }
        else
        {
            using var dialog = new FolderBrowserDialog { Description = _localization.Get("select_backup_destination"), UseDescriptionForTitle = true, ShowNewFolderButton = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) _destination.Text = dialog.SelectedPath;
        }
        UpdateEstimate();
    }

    private async Task BrowseRestoreSourceAsync()
    {
        using var dialog = new OpenFileDialog
        {
            Title = _localization.Get("choose_backup_title"),
            Filter = $"{_localization.Get("zip_filter")}|{_localization.Get("all_files_filter")}",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _restoreSource.Text = dialog.FileName;
            await LoadRestoreSourceAsync(dialog.FileName);
            return;
        }
        using var folder = new FolderBrowserDialog { Description = _localization.Get("select_backup_folder"), UseDescriptionForTitle = true };
        if (folder.ShowDialog(this) == DialogResult.OK)
        {
            _restoreSource.Text = folder.SelectedPath;
            await LoadRestoreSourceAsync(folder.SelectedPath);
        }
    }

    private async Task LoadRestoreSourceAsync(string source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            _restoreSummary.Text = _localization.Get("path_required");
            return;
        }
        _loadCancellation?.Cancel();
        _loadCancellation?.Dispose();
        var loadCancellation = new CancellationTokenSource();
        _loadCancellation = loadCancellation;
        _startButton.Enabled = false;
        _cancelButton.Enabled = true;
        _tabs.Enabled = false;
        _statusLabel.Text = _localization.Get("loading_backup");
        try
        {
            var loaded = await _restoreService.LoadAsync(source, loadCancellation.Token);
            _loadedBackup?.Dispose();
            _loadedBackup = loaded;
            var manifest = loaded.Manifest;
            UpdateRestoreSummary(manifest);
            _restoreDrivers.Enabled = manifest.IncludedModules.Contains("Drivers", StringComparer.OrdinalIgnoreCase);
            _restoreNetwork.Enabled = manifest.IncludedModules.Contains("Network", StringComparer.OrdinalIgnoreCase);
            _restoreUserData.Enabled = manifest.IncludedModules.Contains("UserData", StringComparer.OrdinalIgnoreCase);
            _restoreSystem.Enabled = manifest.IncludedModules.Contains("SystemProfile", StringComparer.OrdinalIgnoreCase);
            _restoreDrivers.Checked = _restoreDrivers.Enabled;
            _restoreNetwork.Checked = _restoreNetwork.Enabled;
            _restoreUserData.Checked = _restoreUserData.Enabled;
            _restoreSystem.Checked = false;
            _currentOperation = "Restore";
            Log(_localization.Format("loaded_backup", source), "success");
        }
        catch (OperationCanceledException)
        {
            _restoreSummary.Text = _localization.Get("cancelled");
            Log(_localization.Get("cancelled"), "warning");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or OverflowException)
        {
            Log(_localization.Format("invalid_backup_detail", ex.Message), "error");
            _restoreSummary.Text = _localization.Format("invalid_backup_detail", ex.Message);
            _loadedBackup?.Dispose();
            _loadedBackup = null;
        }
        finally
        {
            if (ReferenceEquals(_loadCancellation, loadCancellation))
            {
                _startButton.Enabled = true;
                _cancelButton.Enabled = false;
                _tabs.Enabled = true;
                _loadCancellation = null;
                _statusLabel.Text = _localization.Get("status_ready");
            }
            loadCancellation.Dispose();
        }
    }

    private void UpdateEstimate()
    {
        _selectedValue.Text = new[] { _drivers.Checked, _network.Checked, _userData.Checked, _system.Checked }.Count(x => x).ToString();
        _estimateCancellation?.Cancel();
        _estimateCancellation?.Dispose();
        var cts = new CancellationTokenSource();
        _estimateCancellation = cts;
        var options = GetBackupOptions();
        _ = RefreshEstimateAsync(options, cts.Token);
    }

    private async Task RefreshEstimateAsync(BackupOptions options, CancellationToken token)
    {
        try
        {
            var estimate = await _backupService.EstimateAsync(options, token);
            if (token.IsCancellationRequested || IsDisposed) return;
            var size = FormatSize(estimate.Bytes);
            _estimateValue.Text = estimate.IsApproximate ? _localization.Format("approximate", size) : size;
            var fileEstimate = _localization.Format("estimated_files", estimate.Files);
            _estimateFilesValue.Text = estimate.IsApproximate ? _localization.Format("approximate", fileEstimate) : fileEstimate;
            try
            {
                var space = await Task.Run(() => CheckDiskSpace(options, estimate.Bytes), token);
                if (token.IsCancellationRequested || IsDisposed) return;
                _freeValue.Text = FormatSize(space.TargetAvailable);
                _freeValue.ForeColor = AccentColor;
            }
            catch (InsufficientSpaceException ex)
            {
                _freeValue.Text = FormatSize(ex.AvailableBytes);
                _freeValue.ForeColor = ErrorColor;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                _freeValue.Text = "—";
                _freeValue.ForeColor = AccentColor;
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OverflowException)
        {
            if (!token.IsCancellationRequested && !IsDisposed)
                Log(_localization.Format("estimate_failed", ex.Message), "warning");
        }
    }

    private static string FindExistingParent(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return Environment.CurrentDirectory;
        var current = Path.GetFullPath(path);
        if (File.Exists(current)) current = Path.GetDirectoryName(current)!;
        while (!Directory.Exists(current))
        {
            var parent = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(parent)) return Environment.CurrentDirectory;
            current = parent;
        }
        return current;
    }

    private static string FormatSize(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return $"{value:0.##} {units[unit]}";
    }

    private BackupOptions GetBackupOptions()
    {
        var target = _destination.Text.Trim();
        if (string.IsNullOrWhiteSpace(target)) target = _settingsPath.Text.Trim();
        return new BackupOptions
        {
            DestinationPath = target,
            IsCompressed = _archiveMode.Checked,
            IncludeDrivers = _drivers.Checked,
            IncludeNetwork = _network.Checked,
            IncludeUserData = _userData.Checked,
            IncludeSystemProfile = _system.Checked,
            SkipLargeFiles = _skipLarge.Checked,
            ExcludeTemporaryFiles = _excludeTemp.Checked,
            UserFolders = _folderList.Items.Cast<string>().ToList()
        };
    }

    private async Task StartCurrentOperationAsync()
    {
        if (_tabs.SelectedTab == _driverSearchPage) return; // sürücü sekmesinin kendi düğmeleri var
        if (_tabs.SelectedIndex == 1)
            await StartRestoreAsync();
        else
            await StartBackupAsync();
    }

    private async Task StartBackupAsync()
    {
        var options = GetBackupOptions();
        if (!options.IncludeDrivers && !options.IncludeNetwork && !options.IncludeUserData && !options.IncludeSystemProfile)
        {
            MessageBox.Show(this, _localization.Get("no_modules"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (string.IsNullOrWhiteSpace(_destination.Text))
        {
            MessageBox.Show(this, _localization.Get("need_destination"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (MessageBox.Show(this, _localization.Get("confirm_backup"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        await RunOperationAsync("Backup", async token =>
        {
            var estimate = await _backupService.EstimateAsync(options, token);
            var estimateSize = FormatSize(estimate.Bytes);
            _estimateValue.Text = estimate.IsApproximate ? _localization.Format("approximate", estimateSize) : estimateSize;
            var fileEstimate = _localization.Format("estimated_files", estimate.Files);
            _estimateFilesValue.Text = estimate.IsApproximate ? _localization.Format("approximate", fileEstimate) : fileEstimate;

            var space = await Task.Run(() => CheckDiskSpace(options, estimate.Bytes), token);
            _freeValue.Text = FormatSize(space.TargetAvailable);
            _freeValue.ForeColor = space.TargetRequired > space.TargetAvailable ? ErrorColor : AccentColor;

            var destinationDirectory = options.IsCompressed
                ? Path.GetDirectoryName(Path.GetFullPath(options.DestinationPath))!
                : options.DestinationPath;
            await Task.Run(() => Directory.CreateDirectory(destinationDirectory), token);
            var progress = new Progress<BackupProgress>(value =>
            {
                var percent = estimate.Files <= 0 ? 0 :
                    (int)Math.Clamp(value.CompletedFiles * 100d / estimate.Files, 0, 99);
                _statusLabel.Text = $"{value.Status} ({Math.Min(value.CompletedFiles, estimate.Files):N0}/{estimate.Files:N0})";
                _progressLabel.Text = $"{percent}%";
                _progressBar.Value = percent;
            });
            var result = await Task.Run(() => _backupService.CreateAsync(options, Log, progress, token), token);
            await _historyService.AddAsync(new HistoryEntry
            {
                Operation = "Backup", Path = result.Path,
                HasStructuredSummary = true,
                DriverCount = result.Manifest.DriverCount,
                WifiProfileCount = result.Manifest.WifiProfileCount,
                Summary = _localization.Format("backup_count_summary", result.Manifest.DriverCount, result.Manifest.WifiProfileCount)
            }, CancellationToken.None);
            await RefreshHistoryAsync();
            Log(_localization.Format("files_skipped", result.SkippedItems), "warning");
        });
    }

    private async Task StartRestoreAsync()
    {
        if (_loadedBackup is null || _loadedBackup.SourcePath != Path.GetFullPath(_restoreSource.Text))
            await LoadRestoreSourceAsync(_restoreSource.Text);
        if (_loadedBackup is null)
        {
            MessageBox.Show(this, _localization.Get("path_required"), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (MessageBox.Show(this, _localization.Get("confirm_restore"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        var options = new RestoreOptions
        {
            SourcePath = _loadedBackup.SourcePath,
            RestoreDrivers = _restoreDrivers.Checked,
            RestoreNetwork = _restoreNetwork.Checked,
            RestoreUserData = _restoreUserData.Checked,
            RestoreSystemProfile = _restoreSystem.Checked,
            ConflictPolicy = _conflictPolicy.SelectedIndex switch
            {
                1 => FileConflictPolicy.Overwrite,
                2 => FileConflictPolicy.KeepBoth,
                _ => FileConflictPolicy.SkipExisting
            }
        };
        var backup = _loadedBackup;
        _loadedBackup = null;
        await RunOperationAsync("Restore", async token =>
        {
            var result = await Task.Run(() => _restoreService.RestoreAsync(backup, options, Log, token));
            await _historyService.AddAsync(new HistoryEntry
            {
                Operation = "Restore", Path = backup.SourcePath,
                HasStructuredSummary = true,
                RestoredItems = result.RestoredItems,
                SkippedItems = result.SkippedItems,
                FailedItems = result.FailedItems,
                Summary = _localization.Format("restore_count_summary", result.RestoredItems, result.SkippedItems, result.FailedItems)
            }, CancellationToken.None);
            await RefreshHistoryAsync();
            Log(_localization.Format("restore_summary_log", result.RestoredItems, result.SkippedItems, result.FailedItems),
                result.FailedItems > 0 ? "warning" : "success");
        });
    }

    private async Task RunOperationAsync(string operation, Func<CancellationToken, Task> action)
    {
        _currentOperation = operation;
        _operationCancellation?.Dispose();
        _operationCancellation = new CancellationTokenSource();
        _startButton.Enabled = false;
        _cancelButton.Enabled = true;
        _tabs.Enabled = false;
        _progressBar.Value = 0;
        _progressLabel.Text = "0%";
        _statusLabel.Text = _localization.Get(operation == "Backup" ? "backup_running" : "restore_running");
        try
        {
            await action(_operationCancellation.Token);
            _progressBar.Value = 100;
            _progressLabel.Text = "100%";
            _statusLabel.Text = _localization.Get("success");
            Log(_localization.Get("success"), "success");
        }
        catch (OperationCanceledException)
        {
            _statusLabel.Text = _localization.Get("cancelled");
            Log(_localization.Get("cancelled"), "warning");
        }
        catch (InsufficientSpaceException ex)
        {
            _statusLabel.Text = _localization.Get("failed");
            _freeValue.Text = FormatSize(ex.AvailableBytes);
            _freeValue.ForeColor = ErrorColor;
            var message = _localization.Get("insufficient_space") + Environment.NewLine +
                          _localization.Format("insufficient_space_detail", FormatSize(ex.RequiredBytes), FormatSize(ex.AvailableBytes));
            Log(message, "error");
            MessageBox.Show(this, message, _localization.Get("error_title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            _statusLabel.Text = _localization.Get("failed");
            Log(_localization.Format("operation_error", ex) + Environment.NewLine + ex, "error");
            MessageBox.Show(this, _localization.Format("operation_error", ex.Message), _localization.Get("error_title"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _startButton.Enabled = true;
            _cancelButton.Enabled = false;
            _tabs.Enabled = true;
            _operationCancellation.Dispose();
            _operationCancellation = null;
        }
    }

    private void Log(string message, string level)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => Log(message, level));
            return;
        }
        var color = level switch
        {
            "error" => ErrorColor,
            "success" => SuccessColor,
            "highlight" => AccentColor,
            "warning" => ColorTranslator.FromHtml("#F59E0B"),
            _ => MutedColor
        };
        _logBox.SelectionStart = _logBox.TextLength;
        _logBox.SelectionColor = color;
        _logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        _logBox.SelectionColor = _logBox.ForeColor;
        _logBox.ScrollToCaret();
        if (_saveLogsValue)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_logFilePath)!);
                File.AppendAllText(_logFilePath, $"[{DateTime.Now:O}] [{level}] {message}{Environment.NewLine}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _saveLogsValue = false;
                _saveLogs.Checked = false;
                _logBox.AppendText(_localization.Format("log_write_failed", ex.Message) + Environment.NewLine);
            }
        }
    }

    private async Task LoadSettingsAndHistoryAsync()
    {
        try
        {
            if (File.Exists(_settingsFilePath))
            {
                var json = await File.ReadAllTextAsync(_settingsFilePath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json);
                if (settings is not null)
                {
                    _updatingUi = true;
                    _language.SelectedItem = settings.Language is "TR" ? "TR" : "EN";
                    _localization.SetLanguage(settings.Language);
                    _settingsPath.Text = settings.DefaultPath;
                    _saveLogs.Checked = settings.SaveLogs;
                    _saveLogsValue = settings.SaveLogs;
                    _updatingUi = false;
                    if (string.IsNullOrWhiteSpace(_destination.Text)) _destination.Text = settings.DefaultPath;
                }
            }
            else
            {
                _settingsPath.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "W0ltDriverBackups");
                _destination.Text = _settingsPath.Text;
            }
            _logFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "W0ltDriverInstaller", "logs", $"W0ltDriverInstaller_{DateTime.Now:yyyyMMdd}.log");
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Log(_localization.Format("settings_load_failed", ex.Message), "warning");
        }
        await RefreshHistoryAsync();
        UpdateEstimate();
    }

    private async Task SaveSettingsAsync()
    {
        try
        {
            var settings = new AppSettings
            {
                Language = _localization.Language,
                DefaultPath = _settingsPath.Text.Trim(),
                SaveLogs = _saveLogs.Checked
            };
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsFilePath)!);
            await File.WriteAllTextAsync(_settingsFilePath, JsonSerializer.Serialize(settings, JsonOptions));
            _saveLogsValue = settings.SaveLogs;
            _destination.Text = settings.DefaultPath;
            Log(_localization.Get("settings_saved"), "success");
            UpdateEstimate();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log(_localization.Format("settings_save_failed", ex.Message), "error");
        }
    }

    private async Task RefreshHistoryAsync()
    {
        try
        {
            _historyEntries = (await _historyService.GetEntriesAsync()).ToList();
            _historyList.BeginUpdate();
            _historyList.Items.Clear();
            foreach (var entry in _historyEntries) _historyList.Items.Add(entry);
            _historyList.EndUpdate();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            Log(_localization.Format("history_load_failed", ex.Message), "error");
        }
    }

    private void OpenSelectedHistory()
    {
        if (_historyList.SelectedItem is not HistoryEntry entry) return;
        try
        {
            if (Directory.Exists(entry.Path))
                Process.Start(new ProcessStartInfo("explorer.exe", entry.Path) { UseShellExecute = true });
            else if (File.Exists(entry.Path))
                Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{entry.Path}\"") { UseShellExecute = true });
            else
                Log(_localization.Get("history_path_missing"), "warning");
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            Log(_localization.Format("open_path_failed", ex.Message), "error");
        }
    }

    private async Task SendSelectedHistoryToRestoreAsync()
    {
        if (_historyList.SelectedItem is not HistoryEntry entry) return;
        _restoreSource.Text = entry.Path;
        _currentOperation = "Restore";
        _tabs.SelectedIndex = 1;
        await LoadRestoreSourceAsync(entry.Path);
    }

    private void BrowseSettingsPath()
    {
        using var dialog = new FolderBrowserDialog { Description = _localization.Get("select_default_folder"), UseDescriptionForTitle = true };
        if (dialog.ShowDialog(this) == DialogResult.OK) _settingsPath.Text = dialog.SelectedPath;
    }

    private string LocalizeModuleName(string module) => module switch
    {
        "Drivers" => _localization.Get("drivers"),
        "Network" => _localization.Get("network"),
        "UserData" => _localization.Get("userdata"),
        "SystemProfile" => _localization.Get("system"),
        _ => module
    };

    private void UpdateRestoreSummary(BackupManifest manifest)
    {
        _restoreSummary.Text = _localization.Format("restore_card_summary",
            manifest.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
            manifest.MachineName, manifest.WindowsBuild, manifest.DriverCount,
            manifest.WifiProfileCount, FormatSize(manifest.TotalSizeBytes),
            string.Join(", ", manifest.IncludedModules.Select(LocalizeModuleName)));
    }

    private void ApplyLocalization()
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            BeginInvoke(ApplyLocalization);
            return;
        }
        Text = _localization.Get("app_title");
        _backupPage.Text = _localization.Get("backup");
        _restorePage.Text = _localization.Get("restore");
        _historyPage.Text = _localization.Get("history");
        _settingsPage.Text = _localization.Get("settings");
        foreach (var (key, controls) in _localizedControls)
        {
            foreach (var control in controls)
            {
                if (control is Button button) button.Text = _localization.Get(key);
                else if (control is Label label) label.Text = _localization.Get(key);
            }
        }
        _drivers.Text = _localization.Get("drivers");
        _network.Text = _localization.Get("network");
        _userData.Text = _localization.Get("userdata");
        _system.Text = _localization.Get("system");
        _restoreDrivers.Text = _localization.Get("drivers");
        _restoreNetwork.Text = _localization.Get("network");
        _restoreUserData.Text = _localization.Get("userdata");
        _restoreSystem.Text = _localization.Get("system");
        _folderMode.Text = _localization.Get("folder");
        _archiveMode.Text = _localization.Get("archive");
        _skipLarge.Text = _localization.Get("skip_large");
        _excludeTemp.Text = _localization.Get("exclude_temp");
        _saveLogs.Text = _localization.Get("save_logs");
        _refreshButton.AccessibleName = _localization.Get("refresh");
        if (_loadedBackup is not null) UpdateRestoreSummary(_loadedBackup.Manifest);
        _conflictPolicy.Items.Clear();
        _conflictPolicy.Items.AddRange([_localization.Get("skip_existing"), _localization.Get("overwrite"), _localization.Get("keep_both")]);
        if (_conflictPolicy.Items.Count > 0) _conflictPolicy.SelectedIndex = Math.Clamp(_conflictPolicy.SelectedIndex, 0, _conflictPolicy.Items.Count - 1);
        _language.SelectedItem = _localization.Language;
        if (_loadCancellation is not null)
            _statusLabel.Text = _localization.Get("loading_backup");
        else if (_operationCancellation is not null)
            _statusLabel.Text = _localization.Get(_currentOperation == "Backup" ? "backup_running" : "restore_running");
        else
            _statusLabel.Text = _localization.Get("status_ready");
        _startButton.Text = _localization.Get("start");
        _cancelButton.Text = _localization.Get("cancel");
        _showLogButton.Text = _localization.Get("show_log");
        _progressLabel.Text = _progressBar.Value == 100 ? "100%" : "0%";
    }

    // ------------------------------------------------------------------ Sürücü ara sekmesi
    // Kontroller MainForm.Designer.cs içindeki _driverSearchPage sekmesinde tanımlıdır.

    private DriverSearchService _driverSearch = null!;
    private OemDriverService _oem = null!;
    private OemInfo? _oemInfo;
    private WebDriverSearchService _webSearch = null!;
    private Point? _dsDragStart;
    private bool _dsDragging;
    private ColumnHeader[] _dsColumns = [];
    private CancellationTokenSource? _dsCancellation;
    private bool _dsBusy;

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string? subIdList);

    private Control[] OemControls => [_dsOemFindButton, _dsOemSiteButton, _dsHwidWebButton, _dsUrlButton];

    private void ConfigureDriverSearchInterface()
    {
        _driverSearch = new DriverSearchService(new ProcessRunner(_localization), _localization);
        _oem = new OemDriverService(new ProcessRunner(_localization), _localization);
        _webSearch = new WebDriverSearchService(_localization);
        ConfigureLinkContextMenu();
        _dsColumns =[_dsColSource, _dsColTitle, _dsColProvider, _dsColClass, _dsColModel, _dsColDate, _dsColSize];

        _dsList.HandleCreated += (_, _) =>
        {
            try { _ = SetWindowTheme(_dsList.Handle, "DarkMode_Explorer", null); } catch { /* eski Windows */ }
        };
        _dsList.DoubleClick += (_, _) =>
        {
            if (_dsList.SelectedItems.Count > 0)
                _dsList.SelectedItems[0].Checked = !_dsList.SelectedItems[0].Checked;
        };

        RegisterLocalizedControl("ds_title", _dsTitle);
        RegisterLocalizedControl("ds_hint", _dsHint);
        RegisterLocalizedControl("scan_wu", _dsScanWuButton);
        RegisterLocalizedControl("scan_devices", _dsScanDevicesButton);
        RegisterLocalizedControl("search_btn", _dsSearchButton);
        RegisterLocalizedControl("oem_find", _dsOemFindButton);
        RegisterLocalizedControl("oem_site", _dsOemSiteButton);
        RegisterLocalizedControl("hwid_web", _dsHwidWebButton);
        RegisterLocalizedControl("add_url", _dsUrlButton);
        RegisterLocalizedControl("open_downloads", _dsOpenFolderButton);
        RegisterLocalizedControl("add_files", _dsAddButton);
        RegisterLocalizedControl("remove_selected", _dsRemoveButton);
        RegisterLocalizedControl("download_only", _dsDownloadButton);
        RegisterLocalizedControl("download_install", _dsInstallButton);

        _dsScanWuButton.Click += async (_, _) => await RunDriverSearchAsync(ScanWindowsUpdateAsync);
        _dsScanDevicesButton.Click += async (_, _) => await RunDriverSearchAsync(ScanMissingDriversAsync);
        _dsSearchButton.Click += async (_, _) => await RunDriverSearchAsync(SearchCatalogFromBoxAsync);
        _dsQuery.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await RunDriverSearchAsync(SearchCatalogFromBoxAsync);
        };
        _dsOemFindButton.Click += async (_, _) => await RunDriverSearchAsync(FindFromManufacturerAsync);
        _dsOemSiteButton.Click += async (_, _) => await OpenManufacturerSiteAsync();
        _dsHwidWebButton.Click += async (_, _) => await RunDriverSearchAsync(SearchDriverOnWebAsync);
        _dsUrlButton.Click += (_, _) => AddUrlCandidate();
        _dsDownloadButton.Click += async (_, _) => await DownloadSelectedAsync(install: false);
        _dsInstallButton.Click += async (_, _) => await DownloadSelectedAsync(install: true);
        _dsOpenFolderButton.Click += (_, _) => OpenDownloadsFolder();
        _dsAddButton.Click += (_, _) => BrowseLocalDrivers();
        _dsRemoveButton.Click += (_, _) => RemoveSelectedRows();
        _dsList.FilesDropped += paths => { if (!_dsBusy) AddLocalPaths(paths); };
        _dsList.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Delete || _dsBusy) return;
            e.Handled = true;
            RemoveSelectedRows();
        };
        _dsList.MouseDown += DsListMouseDown;
        _dsList.MouseMove += DsListMouseMove;
        _dsList.MouseUp += DsListMouseUp;
        _dsList.InsertionMark.Color = AccentColor;
        _cancelButton.Click += (_, _) => _dsCancellation?.Cancel();

        _localization.LanguageChanged += (_, _) =>
        {
            ApplyDriverSearchLocalization();
            UpdateOemInfoLabel();
        };
        FormClosing += (_, _) => _dsCancellation?.Cancel();

        ApplyLocalization();
        ApplyDriverSearchLocalization();
        _ = LoadOemInfoAsync();
    }

    private void ApplyDriverSearchLocalization()
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(ApplyDriverSearchLocalization); return; }
        _driverSearchPage.Text = _localization.Get("driver_search");
        string[] keys = ["col_source", "col_title", "col_provider", "col_class", "col_model", "col_date", "col_size"];
        for (var i = 0; i < keys.Length; i++) _dsColumns[i].Text = _localization.Get(keys[i]);
        _dsQuery.PlaceholderText = _localization.Get("catalog_search_label");
        foreach (ListViewItem item in _dsList.Items)
            if (item.Tag is DriverCandidate c) item.Text = SourceName(c.Source);
    }

    private string SourceName(DriverSource source) => _localization.Get(source switch
    {
        DriverSource.WindowsUpdate => "src_wu",
        DriverSource.MicrosoftCatalog => "src_catalog",
        DriverSource.Oem => "src_oem",
        DriverSource.Web => "src_web",
        _ => "src_local"
    });

    // ------------------------------------------------------------------ arama

    private async Task RunDriverSearchAsync(Func<CancellationToken, Task> search)
    {
        if (_dsBusy) return;
        await RunDriverTaskAsync(async token =>
        {
            _statusLabel.Text = _localization.Get("searching");
            await search(token);
            var count = _dsList.Items.Count;
            var message = count == 0 ? _localization.Get("no_results") : _localization.Format("found_count", count);
            _statusLabel.Text = message;
            Log(message, count == 0 ? "warning" : "success");
        });
    }

    private async Task ScanWindowsUpdateAsync(CancellationToken token)
    {
        var found = await _driverSearch.SearchWindowsUpdateAsync(token);
        FillDriverList(found, append: false);
    }

    private async Task SearchCatalogFromBoxAsync(CancellationToken token)
    {
        var query = _dsQuery.Text.Trim();
        if (query.Length == 0)
        {
            MessageBox.Show(this, _localization.Get("enter_query"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var found = await _driverSearch.SearchCatalogAsync(DriverSearchService.BuildCatalogQuery(query), token);
        FillDriverList(found, append: false);
    }

    private async Task ScanMissingDriversAsync(CancellationToken token)
    {
        var devices = await _driverSearch.FindProblemDevicesAsync(token);
        if (devices.Count == 0)
        {
            FillDriverList([], append: false);
            Log(_localization.Get("no_problem_devices"), "success");
            return;
        }
        Log(_localization.Format("devices_found", devices.Count), "highlight");

        var all = new List<DriverCandidate>();
        var seenQueries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var device in devices)
        {
            token.ThrowIfCancellationRequested();
            var query = DriverSearchService.BuildCatalogQuery(device.HardwareIds[0]);
            Log(_localization.Format("device_line", device.Name, device.ErrorCode, query), "info");
            if (!seenQueries.Add(query)) continue;
            try
            {
                var results = await _driverSearch.SearchCatalogAsync(query, token);
                // Her aygıt için en yeni birkaç sonucu göster
                foreach (var r in results.Take(5))
                    if (all.All(x => x.CatalogId != r.CatalogId)) all.Add(r);
            }
            catch (HttpRequestException ex)
            {
                Log(_localization.Format("search_failed", ex.Message), "warning");
            }
        }
        FillDriverList(all, append: false);
    }

    private void FillDriverList(IEnumerable<DriverCandidate> items, bool append)
    {
        _dsList.BeginUpdate();
        if (!append) _dsList.Items.Clear();
        foreach (var c in items)
        {
            var item = new ListViewItem(SourceName(c.Source)) { Tag = c };
            item.SubItems.Add(c.Title);
            item.SubItems.Add(c.Provider);
            item.SubItems.Add(c.Class);
            item.SubItems.Add(c.Version);
            item.SubItems.Add(c.Date?.ToString("yyyy-MM-dd") ?? string.Empty);
            item.SubItems.Add(c.SizeBytes > 0 ? FormatSize(c.SizeBytes) : string.Empty);
            _dsList.Items.Add(item);
        }
        _dsList.EndUpdate();
    }

    // ------------------------------------------------------------------ indirme / kurulum

    private async Task DownloadSelectedAsync(bool install)
    {
        if (_dsBusy) return;
        var selected = _dsList.CheckedItems.Cast<ListViewItem>().Select(i => (DriverCandidate)i.Tag!).ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show(this, _localization.Get("nothing_selected"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var prompt = _localization.Get(install ? "confirm_install" : "confirm_download");
        if (MessageBox.Show(this, prompt, Text, MessageBoxButtons.YesNo,
                install ? MessageBoxIcon.Warning : MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        var untrustedHosts = selected
            .Where(c => c.Source == DriverSource.Web && Uri.TryCreate(c.DownloadUrl, UriKind.Absolute, out var u) && !OemDriverService.IsTrustedHost(u))
            .Select(c => new Uri(c.DownloadUrl).Host).Distinct().ToList();
        if (untrustedHosts.Count > 0 &&
            MessageBox.Show(this, _localization.Format("web_untrusted_confirm", string.Join(", ", untrustedHosts)), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        await RunDriverTaskAsync(async token =>
        {
            // Liste sırası korunur: ardışık aynı kaynaklı satırlar tek grup olarak işlenir.
            var runs = new List<List<DriverCandidate>>();
            foreach (var c in selected)
            {
                if (runs.Count == 0 || runs[^1][0].Source != c.Source) runs.Add([]);
                runs[^1].Add(c);
            }

            int ok = 0, failed = 0;
            var reboot = false;
            for (var r = 0; r < runs.Count; r++)
            {
                token.ThrowIfCancellationRequested();
                var run = runs[r];
                var runIndex = r;
                var progress = new Progress<int>(p =>
                {
                    var total = (runIndex * 100 + Math.Clamp(p, 0, 100)) / runs.Count;
                    _progressBar.Value = Math.Clamp(total, 0, 100);
                    _progressLabel.Text = $"{_progressBar.Value}%";
                });

                DriverInstallResult result;
                switch (run[0].Source)
                {
                    case DriverSource.WindowsUpdate:
                        _statusLabel.Text = _localization.Format("downloading_item", run[0].Title);
                        result = await _driverSearch.DownloadAndInstallWindowsUpdateAsync(run, install, Log, progress, token);
                        break;
                    case DriverSource.MicrosoftCatalog:
                        result = await _driverSearch.DownloadAndInstallCatalogAsync(run, install, Log, progress, token);
                        break;
                    case DriverSource.Oem:
                    case DriverSource.Web:
                        result = await _oem.DownloadAndInstallAsync(run, install, Log, progress, token);
                        break;
                    default:
                        if (install)
                        {
                            result = await _driverSearch.InstallLocalAsync(run, Log, progress, token);
                        }
                        else
                        {
                            foreach (var skipped in run) Log(_localization.Format("local_skipped", skipped.Title), "warning");
                            result = new DriverInstallResult(0, 0, false);
                        }
                        break;
                }
                ok += result.Succeeded; failed += result.Failed; reboot |= result.RebootRequired;
            }

            _progressBar.Value = 100;
            _progressLabel.Text = "100%";
            var summary = _localization.Format("ds_done", ok, failed);
            _statusLabel.Text = summary;
            Log(summary, failed > 0 ? "warning" : "success");
            if (reboot)
            {
                Log(_localization.Get("reboot_required"), "warning");
                MessageBox.Show(this, _localization.Get("reboot_required"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        });
    }

    private async Task RunDriverTaskAsync(Func<CancellationToken, Task> action)
    {
        _dsBusy = true;
        _dsCancellation?.Dispose();
        _dsCancellation = new CancellationTokenSource();
        SetDriverSearchControlsEnabled(false);
        _cancelButton.Enabled = true;
        _progressBar.Value = 0;
        _progressLabel.Text = "0%";
        try
        {
            await action(_dsCancellation.Token);
        }
        catch (OperationCanceledException)
        {
            _statusLabel.Text = _localization.Get("cancelled");
            Log(_localization.Get("cancelled"), "warning");
        }
        catch (Exception ex)
        {
            _statusLabel.Text = _localization.Get("failed");
            Log(_localization.Format("search_failed", ex.Message), "error");
            MessageBox.Show(this, _localization.Format("operation_error", ex.Message), _localization.Get("error_title"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _cancelButton.Enabled = false;
            SetDriverSearchControlsEnabled(true);
            _dsBusy = false;
        }
    }

    private void SetDriverSearchControlsEnabled(bool enabled)
    {
        foreach (Control c in new Control[] { _dsScanWuButton, _dsScanDevicesButton, _dsSearchButton, _dsQuery,
                     _dsDownloadButton, _dsInstallButton, _dsAddButton, _dsRemoveButton, _dsList }
                     .Concat(OemControls))
            c.Enabled = enabled;
    }

    private void OpenDownloadsFolder()
    {
        try
        {
            Directory.CreateDirectory(DriverSearchService.DownloadRoot);
            Process.Start(new ProcessStartInfo("explorer.exe", DriverSearchService.DownloadRoot) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Log(_localization.Format("open_path_failed", ex.Message), "error");
        }
    }

    // ------------------------------------------------------------------ yerel dosya ekleme / düzenleme

    private void BrowseLocalDrivers()
    {
        using var dialog = new OpenFileDialog
        {
            Title = _localization.Get("add_dialog_title"),
            Filter = _localization.Get("driver_files_filter"),
            Multiselect = true,
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == DialogResult.OK) AddLocalPaths(dialog.FileNames);
    }

    private void AddLocalPaths(IEnumerable<string> paths)
    {
        var existing = _dsList.Items.Cast<ListViewItem>()
            .Select(i => (i.Tag as DriverCandidate)?.LocalPath)
            .Where(p => !string.IsNullOrEmpty(p))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = 0;
        _dsList.BeginUpdate();
        try
        {
            foreach (var path in paths)
            {
                var isFolder = Directory.Exists(path);
                var extension = Path.GetExtension(path).ToLowerInvariant();
                if (!isFolder && extension is not (".inf" or ".cab"))
                {
                    Log(_localization.Format("unsupported_drop", path), "warning");
                    continue;
                }
                if (!existing.Add(path)) continue;

                DateTime? modified = null;
                long size = 0;
                try
                {
                    modified = isFolder ? Directory.GetLastWriteTime(path) : File.GetLastWriteTime(path);
                    if (!isFolder) size = new FileInfo(path).Length;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

                var candidate = new DriverCandidate
                {
                    Source = DriverSource.Local,
                    Title = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar)) is { Length: > 0 } name ? name : path,
                    Provider = path,
                    Class = isFolder ? _localization.Get("class_folder") : extension.TrimStart('.').ToUpperInvariant(),
                    Date = modified,
                    SizeBytes = size,
                    LocalPath = path
                };
                var item = new ListViewItem(SourceName(candidate.Source)) { Tag = candidate, Checked = true };
                item.SubItems.Add(candidate.Title);
                item.SubItems.Add(candidate.Provider);
                item.SubItems.Add(candidate.Class);
                item.SubItems.Add(candidate.Version);
                item.SubItems.Add(candidate.Date?.ToString("yyyy-MM-dd") ?? string.Empty);
                item.SubItems.Add(size > 0 ? FormatSize(size) : string.Empty);
                _dsList.Items.Add(item);
                added++;
            }
        }
        finally
        {
            _dsList.EndUpdate();
        }
        if (added > 0) Log(_localization.Format("local_added", added), "success");
    }

    private void RemoveSelectedRows()
    {
        if (_dsList.SelectedItems.Count == 0) return;
        _dsList.BeginUpdate();
        foreach (var item in _dsList.SelectedItems.Cast<ListViewItem>().ToList())
            _dsList.Items.Remove(item);
        _dsList.EndUpdate();
    }

    // Satırları fare ile sürükleyerek yeniden sıralama (OLE kullanmadan; yönetici modunda da çalışır).

    private void DsListMouseDown(object? sender, MouseEventArgs e)
    {
        _dsDragStart = null;
        _dsDragging = false;
        if (e.Button != MouseButtons.Left || _dsBusy) return;
        var hit = _dsList.HitTest(e.Location);
        if (hit.Item is not null && hit.Location != ListViewHitTestLocations.StateImage)
            _dsDragStart = e.Location;
    }

    private void DsListMouseMove(object? sender, MouseEventArgs e)
    {
        if (_dsDragStart is not { } start || (e.Button & MouseButtons.Left) == 0) return;
        if (!_dsDragging)
        {
            var size = SystemInformation.DragSize;
            if (Math.Abs(e.X - start.X) < size.Width && Math.Abs(e.Y - start.Y) < size.Height) return;
            _dsDragging = true;
            _dsList.Cursor = Cursors.SizeAll;
        }
        var index = _dsList.InsertionMark.NearestIndex(e.Location);
        if (index < 0) return;
        var bounds = _dsList.GetItemRect(index);
        _dsList.InsertionMark.AppearsAfterItem = e.Y > bounds.Top + bounds.Height / 2;
        _dsList.InsertionMark.Index = index;
        _dsList.Items[index].EnsureVisible();
    }

    private void DsListMouseUp(object? sender, MouseEventArgs e)
    {
        var wasDragging = _dsDragging;
        var markIndex = _dsList.InsertionMark.Index;
        var after = _dsList.InsertionMark.AppearsAfterItem;
        _dsDragStart = null;
        _dsDragging = false;
        _dsList.Cursor = Cursors.Default;
        _dsList.InsertionMark.Index = -1;
        if (!wasDragging || markIndex < 0 || e.Button != MouseButtons.Left) return;

        var moving = _dsList.SelectedItems.Cast<ListViewItem>().OrderBy(i => i.Index).ToList();
        if (moving.Count == 0) return;
        var insertAt = markIndex + (after ? 1 : 0);
        insertAt -= moving.Count(i => i.Index < insertAt);

        _dsList.BeginUpdate();
        foreach (var item in moving) _dsList.Items.Remove(item);
        insertAt = Math.Clamp(insertAt, 0, _dsList.Items.Count);
        foreach (var item in moving)
        {
            _dsList.Items.Insert(insertAt++, item);
            item.Selected = true;
        }
        _dsList.EndUpdate();
    }

    private async Task<OemInfo> GetOemInfoAsync() => _oemInfo ??= await OemDriverService.DetectAsync();

    private async Task LoadOemInfoAsync()
    {
        try
        {
            await GetOemInfoAsync();
            UpdateOemInfoLabel();
        }
        catch (Exception ex)
        {
            Log(_localization.Format("search_failed", ex.Message), "warning");
        }
    }

    private void UpdateOemInfoLabel()
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(UpdateOemInfoLabel); return; }
        _dsOemInfoLabel.Text = _oemInfo is { Display.Length: > 0 } info
            ? _localization.Format("oem_this_pc", info.Display)
            : _localization.Get("oem_unknown_pc");
    }

    // ------------------------------------------------------------------ üreticiden bul

    private async Task FindFromManufacturerAsync(CancellationToken token)
    {
        var info = await GetOemInfoAsync();
        UpdateOemInfoLabel();
        Log(_localization.Format("oem_this_pc", info.Display), "highlight");

        if (!OemDriverService.HasCatalog(info.Vendor))
        {
            FillDriverList([], append: false);
            Log(_localization.Format("oem_no_catalog", info.VendorName), "warning");
            OfferSupportPage(info);
            return;
        }

        List<DriverCandidate> found;
        try
        {
            found = await _oem.SearchAsync(info, Log, token);
        }
        catch (HttpRequestException ex)
        {
            Log(_localization.Format("search_failed", ex.Message), "warning");
            found = [];
        }
        FillDriverList(found, append: false);
        if (found.Count == 0)
        {
            Log(_localization.Get("oem_nothing_found"), "warning");
            OfferSupportPage(info);
        }
    }

    private void OfferSupportPage(OemInfo info)
    {
        if (MessageBox.Show(this, _localization.Get("oem_open_prompt"), Text, MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes)
            OpenUrl(OemDriverService.BuildSupportUrl(info));
    }

    private async Task OpenManufacturerSiteAsync()
    {
        var info = await GetOemInfoAsync();
        UpdateOemInfoLabel();
        OpenUrl(OemDriverService.BuildSupportUrl(info));
    }

    // ------------------------------------------------------------------ webde sürücü ara (arka planda)

    private const int MaxWebSearchTargets = 4;

    /// <summary>
    /// Kutuya yazılan kimlik/anahtar kelime için (boşsa sürücüsü eksik aygıtlar, onlar da yoksa bu bilgisayarın modeli için)
    /// arka planda internette arama yapar; bulunan indirme bağlantılarını listeye ekler ve günlüğe yazar.
    /// </summary>
    private async Task SearchDriverOnWebAsync(CancellationToken token)
    {
        var targets = new List<(string Query, string? Name)>();
        var typed = _dsQuery.Text.Trim();
        if (typed.Length > 0)
        {
            targets.Add((typed, null));
        }
        else
        {
            var devices = await _driverSearch.FindProblemDevicesAsync(token);
            foreach (var device in devices)
            {
                Log(_localization.Format("device_line", device.Name, device.ErrorCode, device.HardwareIds[0]), "info");
                if (targets.All(t => !t.Query.Equals(device.HardwareIds[0], StringComparison.OrdinalIgnoreCase)))
                    targets.Add((device.HardwareIds[0], device.Name));
            }
            if (targets.Count == 0)
            {
                var info = await GetOemInfoAsync();
                UpdateOemInfoLabel();
                if (info.Display.Length > 0) targets.Add((info.Display, null));
            }
        }
        if (targets.Count == 0)
        {
            Log(_localization.Get("no_problem_devices"), "success");
            FillDriverList([], append: false);
            return;
        }
        if (targets.Count > MaxWebSearchTargets)
        {
            Log(_localization.Format("web_limit", MaxWebSearchTargets), "warning");
            targets = targets.Take(MaxWebSearchTargets).ToList();
        }

        var downloads = new List<DriverCandidate>();
        var pages = new List<WebPageHit>();
        foreach (var (query, name) in targets)
        {
            token.ThrowIfCancellationRequested();
            var outcome = await _webSearch.SearchAsync(query, name, Log, token);
            foreach (var d in outcome.Downloads)
                if (downloads.All(x => !x.DownloadUrl.Equals(d.DownloadUrl, StringComparison.OrdinalIgnoreCase))) downloads.Add(d);
            foreach (var p in outcome.Pages)
                if (pages.All(x => x.Url != p.Url)) pages.Add(p);
        }

        FillDriverList(downloads, append: false);
        foreach (var d in downloads) Log(_localization.Format("web_link_found", d.Title, d.DownloadUrl), "highlight");

        if (downloads.Count > 0)
        {
            Log(_localization.Get("web_link_hint"), "info");
            return;
        }

        // İndirilebilir dosya çıkmadı: bulunan üretici sayfalarını bağlantı olarak sun, yoksa tarayıcı aramasını öner.
        foreach (var p in pages.Take(6)) Log(_localization.Format("web_page_found", p.Title, p.Url), "highlight");
        var openUrl = pages.Count > 0
            ? pages[0].Url
            : OemDriverService.BuildHardwareIdSearchUrls(targets[0].Query)[0];
        if (MessageBox.Show(this, _localization.Get(pages.Count > 0 ? "web_open_page_prompt" : "web_open_search_prompt"),
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            OpenUrl(openUrl);
    }

    private void ConfigureLinkContextMenu()
    {
        var copy = new ToolStripMenuItem();
        var open = new ToolStripMenuItem();
        var menu = new ContextMenuStrip();
        menu.Items.Add(copy);
        menu.Items.Add(open);

        DriverCandidate? Selected() =>
            _dsList.SelectedItems.Count > 0 ? _dsList.SelectedItems[0].Tag as DriverCandidate : null;

        menu.Opening += (_, e) =>
        {
            if (Selected() is not { DownloadUrl.Length: > 0 }) { e.Cancel = true; return; }
            copy.Text = _localization.Get("copy_link");
            open.Text = _localization.Get("open_link");
        };
        copy.Click += (_, _) =>
        {
            if (Selected() is not { DownloadUrl.Length: > 0 } c) return;
            try
            {
                Clipboard.SetText(c.DownloadUrl);
                Log(_localization.Format("link_copied", c.DownloadUrl), "success");
            }
            catch (System.Runtime.InteropServices.ExternalException) { /* pano başka program tarafından kilitli */ }
        };
        open.Click += (_, _) =>
        {
            if (Selected() is { DownloadUrl.Length: > 0 } c) OpenUrl(c.DownloadUrl);
        };
        _dsList.ContextMenuStrip = menu;
    }

    private void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            Log(_localization.Format("opened_url", url), "info");
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log(_localization.Format("open_path_failed", ex.Message), "error");
        }
    }

    // ------------------------------------------------------------------ bağlantıdan ekle

    private void AddUrlCandidate()
    {
        if (_dsBusy) return;
        var text = PromptForUrl();
        if (string.IsNullOrWhiteSpace(text)) return;

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            MessageBox.Show(this, _localization.Format("url_invalid", text), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        var fileName = Path.GetFileName(uri.LocalPath);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (extension is not (".exe" or ".zip" or ".cab"))
        {
            MessageBox.Show(this, _localization.Format("untrusted_file", fileName.Length > 0 ? fileName : uri.Host), Text,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        FillDriverList([new DriverCandidate
        {
            Source = DriverSource.Web,
            Title = fileName,
            Provider = uri.Host,
            Class = extension.TrimStart('.').ToUpperInvariant(),
            DownloadUrl = uri.AbsoluteUri
        }], append: true);
        _dsList.Items[_dsList.Items.Count - 1].Checked = true;
        Log(_localization.Format("url_added", uri.Host), OemDriverService.IsTrustedHost(uri) ? "success" : "warning");
    }

    private string? PromptForUrl()
    {
        using var form = new Form
        {
            Text = _localization.Get("url_prompt_title"), StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
            ClientSize = new Size(620, 124), BackColor = BackgroundColor, ForeColor = TextColor, Font = Font
        };
        var label = new Label { Text = _localization.Get("url_prompt_text"), AutoSize = true, Location = new Point(12, 12), ForeColor = TextColor };
        var box = new TextBox
        {
            Location = new Point(12, 40), Size = new Size(596, 27), BackColor = SurfaceColor, ForeColor = TextColor,
            BorderStyle = BorderStyle.FixedSingle
        };
        var ok = new Button
        {
            Text = "OK", DialogResult = DialogResult.OK, Location = new Point(428, 82), Size = new Size(88, 30),
            FlatStyle = FlatStyle.Flat, BackColor = AccentColor, ForeColor = ColorTranslator.FromHtml("#0F1115")
        };
        var cancel = new Button
        {
            Text = _localization.Get("cancel"), DialogResult = DialogResult.Cancel, Location = new Point(522, 82),
            Size = new Size(88, 30), FlatStyle = FlatStyle.Flat, BackColor = SurfaceColor, ForeColor = TextColor
        };
        form.Controls.AddRange([label, box, ok, cancel]);
        form.AcceptButton = ok;
        form.CancelButton = cancel;
        return form.ShowDialog(this) == DialogResult.OK ? box.Text.Trim() : null;
    }

    private sealed class AppSettings
    {
        public string Language { get; set; } = "EN";
        public string DefaultPath { get; set; } = string.Empty;
        public bool SaveLogs { get; set; }
    }

    private sealed class InsufficientSpaceException(long requiredBytes, long availableBytes)
        : Exception("Insufficient free disk space.")
    {
        public long RequiredBytes { get; } = requiredBytes;
        public long AvailableBytes { get; } = availableBytes;
    }

    private sealed record DiskSpaceCheck(long TargetRequired, long TargetAvailable);

    private sealed class DarkTabControlPainter : NativeWindow
    {
        private const int WM_PAINT = 0x000F;
        private const int WM_ERASEBKGND = 0x0014;
        private readonly TabControl _tabs;
        private readonly Color _background;
        private readonly Color _stripBackground;
        private readonly Color _border;

        public DarkTabControlPainter(TabControl tabs, Color background, Color stripBackground, Color border)
        {
            _tabs = tabs;
            _background = background;
            _stripBackground = stripBackground;
            _border = border;
            if (_tabs.IsHandleCreated) AssignHandle(_tabs.Handle);
            _tabs.HandleCreated += (_, _) => { if (Handle == IntPtr.Zero) AssignHandle(_tabs.Handle); };
            _tabs.HandleDestroyed += (_, _) => ReleaseHandle();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_ERASEBKGND)
            {
                m.Result = new IntPtr(1);
                return;
            }
            base.WndProc(ref m);
            if (m.Msg == WM_PAINT && _tabs.IsHandleCreated)
            {
                using var g = Graphics.FromHwnd(_tabs.Handle);
                var display = _tabs.DisplayRectangle;
                var stripHeight = Math.Max(0, display.Top);
                using var stripBrush = new SolidBrush(_stripBackground);
                var rightTabsEdge = 0;
                for (var i = 0; i < _tabs.TabPages.Count; i++)
                    rightTabsEdge = Math.Max(rightTabsEdge, _tabs.GetTabRect(i).Right);

                if (rightTabsEdge < _tabs.Width)
                    g.FillRectangle(stripBrush, rightTabsEdge, 0, _tabs.Width - rightTabsEdge, stripHeight);
                g.FillRectangle(stripBrush, 0, 0, _tabs.Width, 2);

                using var bgBrush = new SolidBrush(_background);
                g.FillRectangle(bgBrush, 0, stripHeight - 2, display.Left, _tabs.Height - stripHeight + 2);
                g.FillRectangle(bgBrush, display.Right, stripHeight - 2, _tabs.Width - display.Right, _tabs.Height - stripHeight + 2);
                g.FillRectangle(bgBrush, 0, display.Bottom, _tabs.Width, _tabs.Height - display.Bottom);

                using var borderPen = new Pen(_border, 1);
                g.DrawLine(borderPen, 0, stripHeight - 2, _tabs.Width, stripHeight - 2);
            }
        }
    }

    private sealed class DarkProgressBarPainter : NativeWindow
    {
        private const int WM_PAINT = 0x000F;
        private const int WM_ERASEBKGND = 0x0014;
        private readonly ProgressBar _bar;
        private readonly Color _track;
        private readonly Color _border;
        private readonly Color _fill;

        public DarkProgressBarPainter(ProgressBar bar, Color track, Color border, Color fill)
        {
            _bar = bar;
            _track = track;
            _border = border;
            _fill = fill;
            if (_bar.IsHandleCreated) AssignHandle(_bar.Handle);
            _bar.HandleCreated += (_, _) => { if (Handle == IntPtr.Zero) AssignHandle(_bar.Handle); };
            _bar.HandleDestroyed += (_, _) => ReleaseHandle();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_ERASEBKGND)
            {
                m.Result = new IntPtr(1);
                return;
            }
            if (m.Msg == WM_PAINT && _bar.IsHandleCreated)
            {
                base.WndProc(ref m);
                using var g = Graphics.FromHwnd(_bar.Handle);
                var rect = _bar.ClientRectangle;
                using var trackBrush = new SolidBrush(_track);
                g.FillRectangle(trackBrush, rect);
                var range = Math.Max(1, _bar.Maximum - _bar.Minimum);
                var ratio = Math.Clamp((_bar.Value - _bar.Minimum) / (double)range, 0d, 1d);
                var fillWidth = (int)Math.Round((rect.Width - 2) * ratio);
                if (fillWidth > 0)
                {
                    using var fillBrush = new SolidBrush(_fill);
                    g.FillRectangle(fillBrush, 1, 1, fillWidth, Math.Max(0, rect.Height - 2));
                }
                using var borderPen = new Pen(_border, 1);
                g.DrawRectangle(borderPen, 0, 0, Math.Max(0, rect.Width - 1), Math.Max(0, rect.Height - 1));
                return;
            }
            base.WndProc(ref m);
        }
    }
}
