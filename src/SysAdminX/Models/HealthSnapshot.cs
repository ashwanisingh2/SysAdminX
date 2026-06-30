namespace SysAdminX.Models;

public sealed class HealthSnapshot
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;
    public double CpuUsagePercent { get; set; }
    public ulong TotalMemoryBytes { get; set; }
    public ulong FreeMemoryBytes { get; set; }
    public string OsCaption { get; set; } = string.Empty;
    public string OsVersion { get; set; } = string.Empty;
    public string OsBuildNumber { get; set; } = string.Empty;
    public TimeSpan Uptime { get; set; }
    public int? PendingWindowsUpdates { get; set; }
    public string? PendingUpdatesError { get; set; }
    public List<DriveHealthInfo> Drives { get; set; } = [];
    public List<StartupAppInfo> StartupApps { get; set; } = [];
    public List<string> Warnings { get; set; } = [];

    public ulong UsedMemoryBytes => TotalMemoryBytes > FreeMemoryBytes ? TotalMemoryBytes - FreeMemoryBytes : 0;
    public double MemoryUsagePercent => TotalMemoryBytes == 0 ? 0 : UsedMemoryBytes * 100.0 / TotalMemoryBytes;
    public string OsDisplay => string.IsNullOrWhiteSpace(OsBuildNumber)
        ? $"{OsCaption} {OsVersion}".Trim()
        : $"{OsCaption} {OsVersion} (Build {OsBuildNumber})".Trim();
}
