using System.Diagnostics;

namespace SysAdminX.Services;

/// <summary>
/// Lists running processes with memory and an approximate CPU% computed from
/// the delta of total processor time between refreshes. Read-only except for
/// EndProcess, which the caller must confirm.
/// </summary>
public sealed class ProcessMonitorService
{
    private readonly RollingFileLogger _logger;
    private readonly Dictionary<int, (TimeSpan Cpu, DateTime At)> _cpuSnapshots = new();

    public ProcessMonitorService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public Task<List<ProcessInfo>> GetProcessesAsync(CancellationToken ct = default)
        => Task.Run(() => GetProcesses(ct), ct);

    private List<ProcessInfo> GetProcesses(CancellationToken ct)
    {
        var list = new List<ProcessInfo>();
        var cores = Environment.ProcessorCount;
        var now = DateTime.UtcNow;
        var seen = new HashSet<int>();

        foreach (var p in Process.GetProcesses())
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var info = new ProcessInfo
                {
                    Id = p.Id,
                    Name = p.ProcessName,
                    MemoryBytes = p.WorkingSet64,
                    Threads = p.Threads.Count
                };

                seen.Add(p.Id);

                // CPU% from delta of TotalProcessorTime.
                try
                {
                    var cpu = p.TotalProcessorTime;
                    if (_cpuSnapshots.TryGetValue(p.Id, out var prev))
                    {
                        var cpuDelta = (cpu - prev.Cpu).TotalMilliseconds;
                        var wall = (now - prev.At).TotalMilliseconds;
                        if (wall > 0)
                            info.CpuPercent = Math.Clamp(cpuDelta / (wall * cores) * 100.0, 0, 100);
                    }
                    _cpuSnapshots[p.Id] = (cpu, now);
                }
                catch { /* access denied for some system processes */ }

                list.Add(info);
            }
            catch { /* process exited or access denied */ }
            finally { p.Dispose(); }
        }

        // Drop snapshots for exited processes.
        foreach (var id in _cpuSnapshots.Keys.Where(k => !seen.Contains(k)).ToList())
            _cpuSnapshots.Remove(id);

        return list
            .OrderByDescending(p => p.MemoryBytes)
            .ToList();
    }

    public bool EndProcess(int pid, bool confirmed)
    {
        if (!confirmed) return false;
        try
        {
            using var p = Process.GetProcessById(pid);
            p.Kill();
            _logger.Info($"ProcessMonitor: ended process {p.ProcessName} (PID {pid}).");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"ProcessMonitor: could not end PID {pid}. It may be protected or need admin rights.", ex);
            return false;
        }
    }
}

public sealed class ProcessInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public long MemoryBytes { get; set; }
    public int Threads { get; set; }
    public double CpuPercent { get; set; }

    public string CpuDisplay => $"{CpuPercent:0.0}%";
    public string MemoryDisplay
    {
        get
        {
            double v = MemoryBytes; string[] u = ["B", "KB", "MB", "GB"]; var i = 0;
            while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
            return $"{v:0.#} {u[i]}";
        }
    }
}
