using System.Management;
using System.Runtime.InteropServices;
using SysAdminX.Models;

namespace SysAdminX.Services;

public sealed class WindowsHealthService
{
    private readonly RollingFileLogger _logger;
    private DateTimeOffset _updatesCacheTime = DateTimeOffset.MinValue;
    private int? _updatesCacheValue;
    private string? _updatesCacheError;
    private static readonly TimeSpan UpdatesCacheDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan WmiQueryTimeout = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan WindowsUpdateQueryTimeout = TimeSpan.FromSeconds(20);

    public WindowsHealthService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public Task<HealthSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
        => Task.Run(() => GetSnapshot(cancellationToken), cancellationToken);

    private HealthSnapshot GetSnapshot(CancellationToken cancellationToken)
    {
        var snapshot = new HealthSnapshot
        {
            Timestamp = DateTimeOffset.Now
        };

        snapshot.CpuUsagePercent = SafeTimedQuery("CPU usage", GetCpuUsagePercent, 0d, snapshot.Warnings);

        OperatingSystemInfo? osInfo = SafeTimedQuery<OperatingSystemInfo?>("OS and memory", GetOperatingSystemInfo, null, snapshot.Warnings);
        if (osInfo is not null)
        {
            snapshot.TotalMemoryBytes = osInfo.TotalMemoryBytes;
            snapshot.FreeMemoryBytes = osInfo.FreeMemoryBytes;
            snapshot.OsCaption = osInfo.Caption;
            snapshot.OsVersion = osInfo.Version;
            snapshot.OsBuildNumber = osInfo.BuildNumber;
            snapshot.Uptime = osInfo.Uptime;
        }

        cancellationToken.ThrowIfCancellationRequested();
        snapshot.Drives = SafeTimedQuery("logical disks", GetFixedDrives, [], snapshot.Warnings);

        cancellationToken.ThrowIfCancellationRequested();
        snapshot.StartupApps = SafeTimedQuery("startup apps", GetStartupApps, [], snapshot.Warnings);

        cancellationToken.ThrowIfCancellationRequested();
        var updates = GetPendingWindowsUpdatesCached(snapshot.Warnings);
        snapshot.PendingWindowsUpdates = updates.Count;
        snapshot.PendingUpdatesError = updates.Error;
        if (!string.IsNullOrWhiteSpace(updates.Error))
            snapshot.Warnings.Add($"Pending Windows Updates: {updates.Error}");

        return snapshot;
    }

    private T SafeTimedQuery<T>(string operation, Func<T> query, T fallback, List<string>? warnings = null, TimeSpan? timeout = null)
    {
        timeout ??= WmiQueryTimeout;

        try
        {
            var task = Task.Run(query);
            if (!task.Wait(timeout.Value))
            {
                var message = $"{operation} timed out after {timeout.Value.TotalSeconds:0} seconds.";
                _logger.Warn(message);
                warnings?.Add(message);
                return fallback;
            }

            return task.GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            var root = ex is AggregateException aggregate && aggregate.InnerException is not null
                ? aggregate.InnerException
                : ex;
            _logger.Error($"Windows Health query failed: {operation}", root);
            warnings?.Add($"{operation}: {root.Message}");
            return fallback;
        }
    }

    private static double GetCpuUsagePercent()
    {
        using var searcher = new ManagementObjectSearcher(
            "root\\CIMV2",
            "SELECT PercentProcessorTime FROM Win32_PerfFormattedData_PerfOS_Processor WHERE Name='_Total'");

        foreach (ManagementObject obj in searcher.Get().Cast<ManagementObject>())
        {
            return Convert.ToDouble(obj["PercentProcessorTime"] ?? 0);
        }

        return 0;
    }

    private static OperatingSystemInfo GetOperatingSystemInfo()
    {
        using var searcher = new ManagementObjectSearcher(
            "root\\CIMV2",
            "SELECT Caption, Version, BuildNumber, LastBootUpTime, TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem");

        foreach (ManagementObject obj in searcher.Get().Cast<ManagementObject>())
        {
            var totalKb = Convert.ToUInt64(obj["TotalVisibleMemorySize"] ?? 0UL);
            var freeKb = Convert.ToUInt64(obj["FreePhysicalMemory"] ?? 0UL);
            var bootRaw = Convert.ToString(obj["LastBootUpTime"]);
            var bootTime = string.IsNullOrWhiteSpace(bootRaw)
                ? DateTime.Now
                : ManagementDateTimeConverter.ToDateTime(bootRaw);

            return new OperatingSystemInfo(
                Convert.ToString(obj["Caption"]) ?? string.Empty,
                Convert.ToString(obj["Version"]) ?? string.Empty,
                Convert.ToString(obj["BuildNumber"]) ?? string.Empty,
                totalKb * 1024,
                freeKb * 1024,
                DateTime.Now - bootTime);
        }

        return new OperatingSystemInfo(string.Empty, string.Empty, string.Empty, 0, 0, TimeSpan.Zero);
    }

    private static List<DriveHealthInfo> GetFixedDrives()
    {
        using var searcher = new ManagementObjectSearcher(
            "root\\CIMV2",
            "SELECT DeviceID, VolumeName, Size, FreeSpace FROM Win32_LogicalDisk WHERE DriveType=3");

        return searcher.Get()
            .Cast<ManagementObject>()
            .Select(obj => new DriveHealthInfo
            {
                Name = Convert.ToString(obj["DeviceID"]) ?? string.Empty,
                Label = Convert.ToString(obj["VolumeName"]) ?? string.Empty,
                TotalBytes = Convert.ToUInt64(obj["Size"] ?? 0UL),
                FreeBytes = Convert.ToUInt64(obj["FreeSpace"] ?? 0UL)
            })
            .OrderBy(d => d.Name)
            .ToList();
    }

    private static List<StartupAppInfo> GetStartupApps()
    {
        using var searcher = new ManagementObjectSearcher(
            "root\\CIMV2",
            "SELECT Name, Command, Location, User FROM Win32_StartupCommand");

        return searcher.Get()
            .Cast<ManagementObject>()
            .Select(obj => new StartupAppInfo
            {
                Name = Convert.ToString(obj["Name"]) ?? string.Empty,
                Command = Convert.ToString(obj["Command"]) ?? string.Empty,
                Location = Convert.ToString(obj["Location"]) ?? string.Empty,
                User = Convert.ToString(obj["User"]) ?? string.Empty
            })
            .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase)
            .Take(10)
            .ToList();
    }

    private PendingUpdatesResult GetPendingWindowsUpdatesCached(List<string>? warnings = null)
    {
        if (DateTimeOffset.Now - _updatesCacheTime < UpdatesCacheDuration)
            return new PendingUpdatesResult(_updatesCacheValue, _updatesCacheError);

        PendingUpdatesResult result;
        try
        {
            var task = Task.Run(GetPendingWindowsUpdatesCount);
            if (!task.Wait(WindowsUpdateQueryTimeout))
            {
                var timeoutMessage = $"Pending Windows Updates timed out after {WindowsUpdateQueryTimeout.TotalSeconds:0} seconds.";
                _logger.Warn(timeoutMessage);
                warnings?.Add(timeoutMessage);
                result = new PendingUpdatesResult(null, timeoutMessage);
            }
            else
            {
                var count = task.GetAwaiter().GetResult();
                result = new PendingUpdatesResult(count, null);
            }
        }
        catch (Exception ex)
        {
            var root = ex is AggregateException aggregate && aggregate.InnerException is not null
                ? aggregate.InnerException
                : ex;
            _logger.Error("Pending Windows Updates check failed.", root);
            warnings?.Add($"Pending Windows Updates: {root.Message}");
            result = new PendingUpdatesResult(null, root.Message);
        }

        _updatesCacheValue = result.Count;
        _updatesCacheError = result.Error;
        _updatesCacheTime = DateTimeOffset.Now;
        return result;
    }

    private static int GetPendingWindowsUpdatesCount()
    {
        object? session = null;
        object? searcher = null;
        object? searchResult = null;
        object? updates = null;

        try
        {
            var updateSessionType = Type.GetTypeFromProgID("Microsoft.Update.Session");
            if (updateSessionType is null)
                throw new InvalidOperationException("Microsoft.Update.Session COM object is unavailable.");

            session = Activator.CreateInstance(updateSessionType)
                ?? throw new InvalidOperationException("Could not create Microsoft.Update.Session.");

            dynamic sessionDynamic = session;
            searcher = sessionDynamic.CreateUpdateSearcher();

            dynamic searcherDynamic = searcher;
            searchResult = searcherDynamic.Search("IsInstalled=0 and Type='Software'");

            dynamic searchResultDynamic = searchResult;
            updates = searchResultDynamic.Updates;

            dynamic updatesDynamic = updates;
            return (int)updatesDynamic.Count;
        }
        finally
        {
            ReleaseComObject(updates);
            ReleaseComObject(searchResult);
            ReleaseComObject(searcher);
            ReleaseComObject(session);
        }
    }

    private static void ReleaseComObject(object? comObject)
    {
        if (comObject is null)
            return;

        try
        {
            if (Marshal.IsComObject(comObject))
                Marshal.FinalReleaseComObject(comObject);
        }
        catch
        {
            // Best-effort cleanup only. Never fail a diagnostics run because COM cleanup failed.
        }
    }

    private sealed record OperatingSystemInfo(
        string Caption,
        string Version,
        string BuildNumber,
        ulong TotalMemoryBytes,
        ulong FreeMemoryBytes,
        TimeSpan Uptime);

    private sealed record PendingUpdatesResult(int? Count, string? Error);
}
