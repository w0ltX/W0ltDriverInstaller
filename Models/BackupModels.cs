namespace W0ltDriverInstaller.Models;

public sealed class BackupManifest
{
    public string AppVersion { get; set; } = "1.1.0";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string MachineName { get; set; } = Environment.MachineName;
    public string UserName { get; set; } = Environment.UserName;
    public string OsVersion { get; set; } = Environment.OSVersion.VersionString;
    public List<string> IncludedModules { get; set; } = [];
    public int DriverCount { get; set; }
    public int WifiProfileCount { get; set; }
    public long TotalFileCount { get; set; }
    public long TotalSizeBytes { get; set; }
    public bool IsCompressed { get; set; }
    public string Processor { get; set; } = string.Empty;
    public long InstalledMemoryBytes { get; set; }
    public string DisplayResolution { get; set; } = string.Empty;
    public int DisplayScalePercent { get; set; }
    public string WindowsBuild { get; set; } = string.Empty;
    public List<DriverInfo> Drivers { get; set; } = [];
    public List<NetworkAdapterInfo> NetworkAdapters { get; set; } = [];
    public List<InstalledAppInfo> InstalledApps { get; set; } = [];
    public List<FileRootInfo> FileRoots { get; set; } = [];
}

public sealed class DriverInfo
{
    public string InfFile { get; set; } = string.Empty;
    public string Class { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string DriverVer { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public List<string> HardwareIds { get; set; } = [];
}

public sealed class NetworkAdapterInfo
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public List<string> Addresses { get; set; } = [];
    public List<string> Gateways { get; set; } = [];
    public List<string> DnsServers { get; set; } = [];
}

public sealed class InstalledAppInfo
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Publisher { get; set; } = string.Empty;
}

public sealed class FileRootInfo
{
    public string SourcePath { get; set; } = string.Empty;
    public string BackupPath { get; set; } = string.Empty;
}

public sealed class BackupOptions
{
    public string DestinationPath { get; set; } = string.Empty;
    public bool IsCompressed { get; set; }
    public bool IncludeDrivers { get; set; }
    public bool IncludeNetwork { get; set; }
    public bool IncludeUserData { get; set; }
    public bool IncludeSystemProfile { get; set; }
    public bool SkipLargeFiles { get; set; }
    public bool ExcludeTemporaryFiles { get; set; }
    public List<string> UserFolders { get; set; } = [];
}

public enum FileConflictPolicy
{
    SkipExisting,
    Overwrite,
    KeepBoth
}

public sealed class RestoreOptions
{
    public string SourcePath { get; set; } = string.Empty;
    public bool RestoreDrivers { get; set; }
    public bool RestoreNetwork { get; set; }
    public bool RestoreUserData { get; set; }
    public bool RestoreSystemProfile { get; set; }
    public FileConflictPolicy ConflictPolicy { get; set; }
}

public sealed class HistoryEntry
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.UtcNow;
    public string Operation { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string MachineName { get; set; } = Environment.MachineName;
    public string Summary { get; set; } = string.Empty;
    public bool HasStructuredSummary { get; set; }
    public int DriverCount { get; set; }
    public int WifiProfileCount { get; set; }
    public int RestoredItems { get; set; }
    public int SkippedItems { get; set; }
    public int FailedItems { get; set; }
}
