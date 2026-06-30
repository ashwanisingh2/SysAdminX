using System.Net;
using System.Net.NetworkInformation;
using SysAdminX.Models;

namespace SysAdminX.Services;

public sealed class LiveDiagnosticsService
{
    private readonly WindowsHealthService _healthService;
    private readonly DiskHealthService _diskHealthService;
    private readonly DiagnosticsReportWriter _htmlWriter;
    private readonly SettingsService _settingsService;
    private readonly RollingFileLogger _logger;

    public LiveDiagnosticsService(
        WindowsHealthService healthService,
        DiskHealthService diskHealthService,
        DiagnosticsReportWriter htmlWriter,
        SettingsService settingsService,
        RollingFileLogger logger)
    {
        _healthService = healthService;
        _diskHealthService = diskHealthService;
        _htmlWriter = htmlWriter;
        _settingsService = settingsService;
        _logger = logger;
    }

    public async Task<DiagnosticReport> RunAsync(CancellationToken cancellationToken = default)
    {
        _logger.Info("Live Diagnostics started.");

        var report = new DiagnosticReport
        {
            Timestamp = DateTimeOffset.Now,
            MachineName = Environment.MachineName
        };

        var results = new List<DiagnosticResult>();

        try
        {
            var health = await _healthService.GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
            report.HealthSnapshot = health;
            results.AddRange(BuildHealthResults(health));
        }
        catch (Exception ex)
        {
            _logger.Error("Live Diagnostics Windows Health section failed.", ex);
            results.Add(new DiagnosticResult
            {
                Category = "Windows Health",
                Name = "Windows Health snapshot",
                Status = DiagnosticStatus.Fail,
                Detail = ex.Message
            });
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (_settingsService.Settings.OfflineMode && _settingsService.Settings.SkipNetworkDiagnosticsInOfflineMode)
        {
            results.Add(new DiagnosticResult
            {
                Category = "Network",
                Name = "Network diagnostics",
                Status = DiagnosticStatus.Skipped,
                Detail = "Skipped because Offline Mode is enabled and Skip Network Diagnostics is turned on."
            });
        }
        else
        {
            results.Add(await RunPingCheckAsync(cancellationToken).ConfigureAwait(false));

            cancellationToken.ThrowIfCancellationRequested();
            results.Add(await RunDnsCheckAsync(cancellationToken).ConfigureAwait(false));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var diskStatuses = await _diskHealthService.GetSmartStatusesAsync(cancellationToken).ConfigureAwait(false);
        results.AddRange(diskStatuses.Select(d => new DiagnosticResult
        {
            Category = "Disk Health",
            Name = d.DiskName,
            Status = d.Status,
            Detail = d.Detail
        }));

        report.Results = results;
        report.HtmlReportPath = _htmlWriter.WriteHtml(report);
        _logger.Info("Live Diagnostics completed.");
        return report;
    }

    private static IEnumerable<DiagnosticResult> BuildHealthResults(HealthSnapshot health)
    {
        yield return new DiagnosticResult
        {
            Category = "Windows Health",
            Name = "CPU usage",
            Status = Threshold(health.CpuUsagePercent, 85, 95),
            Detail = $"CPU utilization is {health.CpuUsagePercent:0.0}%"
        };

        yield return new DiagnosticResult
        {
            Category = "Windows Health",
            Name = "RAM usage",
            Status = Threshold(health.MemoryUsagePercent, 85, 95),
            Detail = $"RAM utilization is {health.MemoryUsagePercent:0.0}% ({DriveHealthInfo.FormatBytes(health.UsedMemoryBytes)} used of {DriveHealthInfo.FormatBytes(health.TotalMemoryBytes)})."
        };

        yield return new DiagnosticResult
        {
            Category = "Windows Health",
            Name = "Operating system",
            Status = DiagnosticStatus.Info,
            Detail = string.IsNullOrWhiteSpace(health.OsDisplay) ? "OS details unavailable." : health.OsDisplay
        };

        yield return new DiagnosticResult
        {
            Category = "Windows Health",
            Name = "Uptime",
            Status = DiagnosticStatus.Info,
            Detail = $"System uptime is {(int)health.Uptime.TotalDays} days, {health.Uptime.Hours} hours, {health.Uptime.Minutes} minutes."
        };

        foreach (var warning in health.Warnings)
        {
            yield return new DiagnosticResult
            {
                Category = "Windows Health",
                Name = "Provider warning",
                Status = DiagnosticStatus.Warn,
                Detail = warning
            };
        }

        if (health.PendingWindowsUpdates is null)
        {
            yield return new DiagnosticResult
            {
                Category = "Windows Health",
                Name = "Pending Windows Updates",
                Status = DiagnosticStatus.Unknown,
                Detail = $"Pending update count unavailable. {health.PendingUpdatesError}"
            };
        }
        else
        {
            yield return new DiagnosticResult
            {
                Category = "Windows Health",
                Name = "Pending Windows Updates",
                Status = UpdatesStatus(health.PendingWindowsUpdates.Value),
                Detail = $"{health.PendingWindowsUpdates.Value} pending software update(s) detected."
            };
        }

        foreach (var drive in health.Drives)
        {
            yield return new DiagnosticResult
            {
                Category = "Disk Space",
                Name = drive.DisplayName,
                Status = DriveFreeStatus(drive.FreePercent),
                Detail = $"{drive.FreePercent:0.0}% free. {drive.Summary}."
            };
        }

        yield return new DiagnosticResult
        {
            Category = "Startup",
            Name = "Startup app inventory",
            Status = health.StartupApps.Count >= 10 ? DiagnosticStatus.Warn : DiagnosticStatus.Pass,
            Detail = $"Showing top {health.StartupApps.Count} startup item(s). If this reaches 10, review startup load."
        };
    }

    private static async Task<DiagnosticResult> RunPingCheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync("8.8.8.8", 3000).ConfigureAwait(false);
            return new DiagnosticResult
            {
                Category = "Network",
                Name = "Ping 8.8.8.8",
                Status = reply.Status == IPStatus.Success ? DiagnosticStatus.Pass : DiagnosticStatus.Fail,
                Detail = reply.Status == IPStatus.Success
                    ? $"Reply received in {reply.RoundtripTime} ms."
                    : $"Ping failed: {reply.Status}."
            };
        }
        catch (Exception ex)
        {
            return new DiagnosticResult
            {
                Category = "Network",
                Name = "Ping 8.8.8.8",
                Status = DiagnosticStatus.Fail,
                Detail = ex.Message
            };
        }
    }

    private static async Task<DiagnosticResult> RunDnsCheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            var addresses = await Dns.GetHostAddressesAsync("www.microsoft.com", cancellationToken).ConfigureAwait(false);
            return new DiagnosticResult
            {
                Category = "Network",
                Name = "DNS resolution",
                Status = addresses.Length > 0 ? DiagnosticStatus.Pass : DiagnosticStatus.Fail,
                Detail = addresses.Length > 0
                    ? $"Resolved www.microsoft.com to {addresses[0]} ({addresses.Length} address record(s))."
                    : "No DNS address records returned."
            };
        }
        catch (Exception ex)
        {
            return new DiagnosticResult
            {
                Category = "Network",
                Name = "DNS resolution",
                Status = DiagnosticStatus.Fail,
                Detail = ex.Message
            };
        }
    }

    private static DiagnosticStatus Threshold(double value, double warn, double fail)
        => value >= fail ? DiagnosticStatus.Fail : value >= warn ? DiagnosticStatus.Warn : DiagnosticStatus.Pass;

    private static DiagnosticStatus UpdatesStatus(int count)
        => count == 0 ? DiagnosticStatus.Pass : count <= 20 ? DiagnosticStatus.Warn : DiagnosticStatus.Fail;

    private static DiagnosticStatus DriveFreeStatus(double freePercent)
        => freePercent < 5 ? DiagnosticStatus.Fail : freePercent < 15 ? DiagnosticStatus.Warn : DiagnosticStatus.Pass;
}
