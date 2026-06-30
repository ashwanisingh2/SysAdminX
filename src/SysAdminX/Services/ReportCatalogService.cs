using System.Diagnostics;
using System.IO;
using SysAdminX.Models;

namespace SysAdminX.Services;

public sealed class ReportCatalogService
{
    private readonly RollingFileLogger _logger;

    public ReportCatalogService(string reportsDirectory, RollingFileLogger logger)
    {
        ReportsDirectory = reportsDirectory;
        _logger = logger;
        Directory.CreateDirectory(ReportsDirectory);
    }

    public string ReportsDirectory { get; }

    public IReadOnlyList<ReportFileInfo> GetReports()
    {
        try
        {
            Directory.CreateDirectory(ReportsDirectory);
            return Directory.EnumerateFiles(ReportsDirectory, "SysAdminX_Diagnostics_*.*", SearchOption.TopDirectoryOnly)
                .Where(path => path.EndsWith(".html", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                .Select(ReportFileInfo.FromFile)
                .OrderByDescending(r => r.CreatedLocal)
                .ThenByDescending(r => r.ModifiedLocal)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to enumerate diagnostic reports.", ex);
            return [];
        }
    }

    public bool OpenReport(ReportFileInfo? report)
    {
        if (report is null || !File.Exists(report.FullPath))
            return false;

        try
        {
            Process.Start(new ProcessStartInfo(report.FullPath) { UseShellExecute = true });
            _logger.Info($"Opened report from catalog: {report.FullPath}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"Failed to open report: {report.FullPath}", ex);
            return false;
        }
    }

    public bool OpenFolder()
    {
        try
        {
            Directory.CreateDirectory(ReportsDirectory);
            Process.Start(new ProcessStartInfo(ReportsDirectory) { UseShellExecute = true });
            _logger.Info($"Opened Reports folder: {ReportsDirectory}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"Failed to open Reports folder: {ReportsDirectory}", ex);
            return false;
        }
    }

    public bool DeleteReport(ReportFileInfo? report)
    {
        if (report is null || !File.Exists(report.FullPath))
            return false;

        try
        {
            File.Delete(report.FullPath);
            _logger.Info($"Deleted report: {report.FullPath}");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"Failed to delete report: {report.FullPath}", ex);
            return false;
        }
    }
}
