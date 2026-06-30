using System.Management;
using SysAdminX.Models;

namespace SysAdminX.Services;

public sealed class DiskHealthService
{
    private readonly RollingFileLogger _logger;

    public DiskHealthService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public Task<List<DiskSmartStatus>> GetSmartStatusesAsync(CancellationToken cancellationToken = default)
        => Task.Run(() => GetSmartStatuses(cancellationToken), cancellationToken);

    private List<DiskSmartStatus> GetSmartStatuses(CancellationToken cancellationToken)
    {
        try
        {
            var smart = QuerySmartPredictFailure();
            if (smart.Count > 0)
                return smart;
        }
        catch (Exception ex)
        {
            _logger.Warn($"SMART PredictFailure WMI query unavailable: {ex.Message}");
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return QueryWin32DiskDriveStatus();
        }
        catch (Exception ex)
        {
            _logger.Error("Disk health fallback query failed.", ex);
            return
            [
                new DiskSmartStatus
                {
                    DiskName = "Disk health",
                    Status = DiagnosticStatus.Unknown,
                    Detail = "Disk health provider unavailable. Try running as administrator or check hardware/vendor WMI support."
                }
            ];
        }
    }

    private static List<DiskSmartStatus> QuerySmartPredictFailure()
    {
        using var searcher = new ManagementObjectSearcher(
            "root\\wmi",
            "SELECT InstanceName, PredictFailure, Reason FROM MSStorageDriver_FailurePredictStatus");

        return searcher.Get()
            .Cast<ManagementObject>()
            .Select(obj =>
            {
                var instance = Convert.ToString(obj["InstanceName"]) ?? "Disk";
                var predictFailure = Convert.ToBoolean(obj["PredictFailure"] ?? false);
                var reason = Convert.ToString(obj["Reason"]) ?? "0";
                return new DiskSmartStatus
                {
                    DiskName = instance,
                    Status = predictFailure ? DiagnosticStatus.Fail : DiagnosticStatus.Pass,
                    Detail = predictFailure
                        ? $"SMART predicts possible disk failure. Reason: {reason}."
                        : "SMART predict-failure status is healthy."
                };
            })
            .ToList();
    }

    private static List<DiskSmartStatus> QueryWin32DiskDriveStatus()
    {
        using var searcher = new ManagementObjectSearcher(
            "root\\CIMV2",
            "SELECT Model, DeviceID, Status FROM Win32_DiskDrive");

        var statuses = searcher.Get()
            .Cast<ManagementObject>()
            .Select(obj =>
            {
                var model = Convert.ToString(obj["Model"]);
                var deviceId = Convert.ToString(obj["DeviceID"]);
                var status = Convert.ToString(obj["Status"]) ?? "Unknown";
                var diagnosticStatus = status.Equals("OK", StringComparison.OrdinalIgnoreCase)
                    ? DiagnosticStatus.Pass
                    : DiagnosticStatus.Warn;

                return new DiskSmartStatus
                {
                    DiskName = string.IsNullOrWhiteSpace(model) ? deviceId ?? "Disk" : model,
                    Status = diagnosticStatus,
                    Detail = $"Win32_DiskDrive status: {status}. SMART predict-failure provider was unavailable; this is a fallback status."
                };
            })
            .ToList();

        if (statuses.Count == 0)
        {
            statuses.Add(new DiskSmartStatus
            {
                DiskName = "Disk health",
                Status = DiagnosticStatus.Unknown,
                Detail = "No disk health entries returned by WMI."
            });
        }

        return statuses;
    }
}
