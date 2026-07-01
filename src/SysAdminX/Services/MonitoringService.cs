using System.Diagnostics;

namespace SysAdminX.Services;

/// <summary>
/// Lightweight live metrics using PerformanceCounter (lower overhead than WMI
/// polling) with a rolling in-memory history window.
/// </summary>
public sealed class MonitoringService : IDisposable
{
    private readonly RollingFileLogger _logger;
    private PerformanceCounter? _cpuCounter;
    private PerformanceCounter? _availableMemCounter;
    private PerformanceCounter? _diskCounter;
    private bool _initialized;
    private ulong _totalMemoryMb;

    public MonitoringService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        try
        {
            _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            _availableMemCounter = new PerformanceCounter("Memory", "Available MBytes");
            _diskCounter = new PerformanceCounter("PhysicalDisk", "% Disk Time", "_Total");
            _totalMemoryMb = GetTotalMemoryMb();
            _cpuCounter.NextValue(); // prime
            _diskCounter.NextValue();
            _initialized = true;
        }
        catch (Exception ex)
        {
            _logger.Warn($"Monitoring: performance counters unavailable: {ex.Message}");
        }
    }

    public Task<MetricSample> SampleAsync(CancellationToken ct = default)
        => Task.Run(() => Sample(), ct);

    private MetricSample Sample()
    {
        EnsureInitialized();
        var sample = new MetricSample { Timestamp = DateTime.Now };

        try
        {
            if (_cpuCounter is not null)
                sample.CpuPercent = Math.Clamp(_cpuCounter.NextValue(), 0, 100);

            if (_availableMemCounter is not null && _totalMemoryMb > 0)
            {
                var availableMb = _availableMemCounter.NextValue();
                var usedMb = _totalMemoryMb - availableMb;
                sample.MemoryPercent = Math.Clamp((double)usedMb / _totalMemoryMb * 100, 0, 100);
                sample.MemoryUsedMb = (long)usedMb;
                sample.MemoryTotalMb = (long)_totalMemoryMb;
            }

            if (_diskCounter is not null)
                sample.DiskPercent = Math.Clamp(_diskCounter.NextValue(), 0, 100);
        }
        catch (Exception ex)
        {
            _logger.Warn($"Monitoring: sample failed: {ex.Message}");
        }

        return sample;
    }

    private static ulong GetTotalMemoryMb()
    {
        try
        {
            using var searcher = new System.Management.ManagementObjectSearcher(
                "SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem");
            foreach (var obj in searcher.Get())
                return Convert.ToUInt64(obj["TotalVisibleMemorySize"] ?? 0UL) / 1024;
        }
        catch { /* ignore */ }
        return 0;
    }

    public void Dispose()
    {
        _cpuCounter?.Dispose();
        _availableMemCounter?.Dispose();
        _diskCounter?.Dispose();
    }
}

public sealed class MetricSample
{
    public DateTime Timestamp { get; set; }
    public double CpuPercent { get; set; }
    public double MemoryPercent { get; set; }
    public double DiskPercent { get; set; }
    public long MemoryUsedMb { get; set; }
    public long MemoryTotalMb { get; set; }
    public string TimeLabel => Timestamp.ToString("HH:mm:ss");
}
