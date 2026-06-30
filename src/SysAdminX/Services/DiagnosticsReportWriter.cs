using System.IO;
using System.Net;
using System.Text;
using SysAdminX.Models;

namespace SysAdminX.Services;

public sealed class DiagnosticsReportWriter
{
    private readonly RollingFileLogger _logger;
    private readonly string _reportsDirectory;

    public DiagnosticsReportWriter(RollingFileLogger logger, string? baseDirectory = null)
    {
        _logger = logger;
        baseDirectory ??= AppContext.BaseDirectory;
        var requestedDirectory = Path.Combine(baseDirectory, "Reports");
        _reportsDirectory = EnsureReportsDirectory(requestedDirectory, Path.Combine(Path.GetTempPath(), "SysAdminX", "Reports"));
    }

    public string ReportsDirectory => _reportsDirectory;

    private string EnsureReportsDirectory(string preferred, string fallback)
    {
        try
        {
            Directory.CreateDirectory(preferred);
            return preferred;
        }
        catch (Exception ex)
        {
            _logger.Warn($"Could not create Reports folder next to the executable. Falling back to temp path. {ex.Message}");
            Directory.CreateDirectory(fallback);
            return fallback;
        }
    }

    public string WriteHtml(DiagnosticReport report)
    {
        Directory.CreateDirectory(_reportsDirectory);
        var fileName = $"SysAdminX_Diagnostics_{report.Timestamp:yyyyMMdd_HHmmss_fff}.html";
        var path = Path.Combine(_reportsDirectory, fileName);
        File.WriteAllText(path, BuildHtml(report), Encoding.UTF8);
        _logger.Info($"Diagnostics HTML report created: {path}");
        return path;
    }

    private static string BuildHtml(DiagnosticReport report)
    {
        var pass = report.Results.Count(r => r.Status == DiagnosticStatus.Pass);
        var warn = report.Results.Count(r => r.Status == DiagnosticStatus.Warn);
        var fail = report.Results.Count(r => r.Status == DiagnosticStatus.Fail);
        var info = report.Results.Count(r => r.Status is DiagnosticStatus.Info or DiagnosticStatus.Unknown or DiagnosticStatus.Skipped);

        var sb = new StringBuilder();
        sb.AppendLine("<!doctype html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("<meta charset=\"utf-8\">");
        sb.AppendLine("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">");
        sb.AppendLine($"<title>SysAdminX Diagnostics - {Html(report.MachineName)}</title>");
        sb.AppendLine("<style>");
        sb.AppendLine("body{margin:0;background:#0f1117;color:#e5edf7;font-family:'Segoe UI',Arial,sans-serif;}main{max-width:1120px;margin:0 auto;padding:36px;}h1{font-size:32px;margin:0 0 8px;}h2{margin-top:32px}.sub{color:#aeb8c8}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(180px,1fr));gap:14px;margin:22px 0}.card{background:#1a2232;border:1px solid #2b3548;border-radius:16px;padding:18px;box-shadow:0 12px 30px rgba(0,0,0,.22)}.metric{font-size:28px;font-weight:700}.label{color:#aeb8c8;font-size:13px}.status{display:inline-block;border-radius:999px;padding:5px 10px;font-weight:700;font-size:12px}.pass{background:#123d2a;color:#70f0ad}.warn{background:#4a3412;color:#ffc76b}.fail{background:#501c24;color:#ff8a9a}.info,.unknown,.skipped{background:#243348;color:#9bd3ff}table{border-collapse:collapse;width:100%;overflow:hidden;border-radius:16px;background:#1a2232;border:1px solid #2b3548}th,td{padding:11px 13px;border-bottom:1px solid #2b3548;text-align:left;vertical-align:top}th{color:#aeb8c8;font-size:12px;text-transform:uppercase;letter-spacing:.08em}tr:last-child td{border-bottom:0}.footer{margin-top:30px;color:#8390a4;font-size:12px}.bar{height:9px;background:#2b3548;border-radius:999px;overflow:hidden;margin-top:10px}.bar>span{display:block;height:100%;background:linear-gradient(90deg,#4cc2ff,#7c5cff)}@media print{body{background:#fff;color:#111827}main{max-width:100%;padding:20px}.card,table{background:#fff;border-color:#d9e2f2;box-shadow:none}.sub,.label,th,.footer{color:#4b5563}} ");
        sb.AppendLine("</style>");
        sb.AppendLine("</head><body><main>");
        sb.AppendLine("<h1>SysAdminX Live Diagnostics Report</h1>");
        sb.AppendLine($"<div class=\"sub\">Machine: <strong>{Html(report.MachineName)}</strong> · Generated: <strong>{Html(report.Timestamp.ToString("yyyy-MM-dd HH:mm:ss zzz"))}</strong></div>");

        sb.AppendLine("<section class=\"grid\">");
        MetricCard(sb, "Pass", pass.ToString(), "pass");
        MetricCard(sb, "Warn", warn.ToString(), "warn");
        MetricCard(sb, "Fail", fail.ToString(), "fail");
        MetricCard(sb, "Info/Unknown", info.ToString(), "info");
        sb.AppendLine("</section>");

        if (report.HealthSnapshot is { } health)
        {
            sb.AppendLine("<h2>Windows Health Snapshot</h2>");
            sb.AppendLine("<section class=\"grid\">");
            MetricCard(sb, "CPU Usage", $"{health.CpuUsagePercent:0}%", StatusClass(Threshold(health.CpuUsagePercent, 85, 95)));
            MetricCard(sb, "RAM Usage", $"{health.MemoryUsagePercent:0}%", StatusClass(Threshold(health.MemoryUsagePercent, 85, 95)));
            MetricCard(sb, "Pending Updates", health.PendingWindowsUpdates?.ToString() ?? "Unknown", health.PendingWindowsUpdates is null ? "unknown" : StatusClass(UpdatesStatus(health.PendingWindowsUpdates.Value)));
            MetricCard(sb, "Uptime", FormatUptime(health.Uptime), "info");
            sb.AppendLine("</section>");

            sb.AppendLine("<div class=\"card\"><div class=\"label\">Operating System</div><div class=\"metric\" style=\"font-size:20px\">" + Html(health.OsDisplay) + "</div></div>");

            sb.AppendLine("<h2>Disk Space</h2><section class=\"grid\">");
            foreach (var drive in health.Drives)
            {
                sb.AppendLine("<div class=\"card\">");
                sb.AppendLine($"<div class=\"label\">{Html(drive.DisplayName)}</div>");
                sb.AppendLine($"<div class=\"metric\">{drive.FreePercent:0}% free</div>");
                sb.AppendLine($"<div class=\"sub\">{Html(drive.Summary)}</div>");
                sb.AppendLine($"<div class=\"bar\"><span style=\"width:{Math.Clamp(drive.UsedPercent, 0, 100):0}%\"></span></div>");
                sb.AppendLine("</div>");
            }
            sb.AppendLine("</section>");

            if (health.Warnings.Count > 0)
            {
                sb.AppendLine("<h2>Provider Warnings</h2>");
                sb.AppendLine("<table><thead><tr><th>Warning</th></tr></thead><tbody>");
                foreach (var warning in health.Warnings)
                    sb.AppendLine($"<tr><td>{Html(warning)}</td></tr>");
                sb.AppendLine("</tbody></table>");
            }

            if (health.StartupApps.Count > 0)
            {
                sb.AppendLine("<h2>Top Startup Apps</h2>");
                sb.AppendLine("<table><thead><tr><th>Name</th><th>Location</th><th>User</th><th>Command</th></tr></thead><tbody>");
                foreach (var app in health.StartupApps)
                {
                    sb.AppendLine("<tr>");
                    sb.AppendLine($"<td>{Html(app.Name)}</td>");
                    sb.AppendLine($"<td>{Html(app.Location)}</td>");
                    sb.AppendLine($"<td>{Html(app.User)}</td>");
                    sb.AppendLine($"<td>{Html(app.Command)}</td>");
                    sb.AppendLine("</tr>");
                }
                sb.AppendLine("</tbody></table>");
            }
        }

        sb.AppendLine("<h2>Check Results</h2>");
        sb.AppendLine("<table><thead><tr><th>Status</th><th>Category</th><th>Check</th><th>Detail</th></tr></thead><tbody>");
        foreach (var result in report.Results)
        {
            var css = StatusClass(result.Status);
            sb.AppendLine("<tr>");
            sb.AppendLine($"<td><span class=\"status {css}\">{Html(result.Status.ToString().ToUpperInvariant())}</span></td>");
            sb.AppendLine($"<td>{Html(result.Category)}</td>");
            sb.AppendLine($"<td>{Html(result.Name)}</td>");
            sb.AppendLine($"<td>{Html(result.Detail)}</td>");
            sb.AppendLine("</tr>");
        }
        sb.AppendLine("</tbody></table>");

        sb.AppendLine("<div class=\"footer\">Generated by SysAdminX Phase 1. Some checks depend on WMI provider availability and current user permissions.</div>");
        sb.AppendLine("</main></body></html>");
        return sb.ToString();
    }

    private static void MetricCard(StringBuilder sb, string label, string value, string statusClass)
    {
        sb.AppendLine("<div class=\"card\">");
        sb.AppendLine($"<div class=\"label\">{Html(label)}</div>");
        sb.AppendLine($"<div class=\"metric\">{Html(value)}</div>");
        sb.AppendLine($"<span class=\"status {statusClass}\">{statusClass.ToUpperInvariant()}</span>");
        sb.AppendLine("</div>");
    }

    private static DiagnosticStatus Threshold(double value, double warn, double fail)
        => value >= fail ? DiagnosticStatus.Fail : value >= warn ? DiagnosticStatus.Warn : DiagnosticStatus.Pass;

    private static DiagnosticStatus UpdatesStatus(int count)
        => count == 0 ? DiagnosticStatus.Pass : count <= 20 ? DiagnosticStatus.Warn : DiagnosticStatus.Fail;

    private static string StatusClass(DiagnosticStatus status)
        => status.ToString().ToLowerInvariant();

    private static string FormatUptime(TimeSpan uptime)
        => $"{(int)uptime.TotalDays}d {uptime.Hours}h {uptime.Minutes}m";

    private static string Html(string? value)
        => WebUtility.HtmlEncode(value ?? string.Empty);
}
