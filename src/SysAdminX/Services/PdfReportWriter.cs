using System.IO;
using System.Text;
using SysAdminX.Models;

namespace SysAdminX.Services;

public sealed class PdfReportWriter
{
    private readonly RollingFileLogger _logger;
    private readonly string _reportsDirectory;

    public PdfReportWriter(RollingFileLogger logger, string? baseDirectory = null)
    {
        _logger = logger;
        baseDirectory ??= AppContext.BaseDirectory;
        var requestedDirectory = Path.Combine(baseDirectory, "Reports");
        _reportsDirectory = EnsureReportsDirectory(requestedDirectory, Path.Combine(Path.GetTempPath(), "SysAdminX", "Reports"));
    }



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

    public string WritePdf(DiagnosticReport report)
    {
        Directory.CreateDirectory(_reportsDirectory);
        var fileName = $"SysAdminX_Diagnostics_{report.Timestamp:yyyyMMdd_HHmmss_fff}.pdf";
        var path = Path.Combine(_reportsDirectory, fileName);

        var lines = BuildTextLines(report);
        var pdfBytes = BuildPdf(lines);
        File.WriteAllBytes(path, pdfBytes);
        _logger.Info($"Diagnostics PDF report created: {path}");
        return path;
    }

    private static List<string> BuildTextLines(DiagnosticReport report)
    {
        var lines = new List<string>
        {
            "SysAdminX Live Diagnostics Report",
            $"Machine: {report.MachineName}",
            $"Generated: {report.Timestamp:yyyy-MM-dd HH:mm:ss zzz}",
            ""
        };

        if (report.HealthSnapshot is { } health)
        {
            lines.Add("WINDOWS HEALTH SNAPSHOT");
            lines.Add($"OS: {health.OsDisplay}");
            lines.Add($"CPU Usage: {health.CpuUsagePercent:0}%");
            lines.Add($"RAM Usage: {health.MemoryUsagePercent:0}% ({DriveHealthInfo.FormatBytes(health.UsedMemoryBytes)} / {DriveHealthInfo.FormatBytes(health.TotalMemoryBytes)})");
            lines.Add($"Uptime: {(int)health.Uptime.TotalDays}d {health.Uptime.Hours}h {health.Uptime.Minutes}m");
            lines.Add($"Pending Updates: {(health.PendingWindowsUpdates?.ToString() ?? "Unknown")}");
            if (health.Warnings.Count > 0)
            {
                lines.Add("");
                lines.Add("PROVIDER WARNINGS");
                foreach (var warning in health.Warnings)
                    lines.Add($"- {warning}");
            }

            lines.Add("");
            lines.Add("DISK SPACE");
            foreach (var drive in health.Drives)
                lines.Add($"- {drive.DisplayName}: {drive.FreePercent:0}% free; {drive.Summary}");
            if (health.StartupApps.Count > 0)
            {
                lines.Add("");
                lines.Add("TOP STARTUP APPS");
                foreach (var app in health.StartupApps)
                    lines.Add($"- {app.Name} | {app.Location} | {app.User}");
            }

            lines.Add("");
        }

        lines.Add($"SUMMARY: Pass={report.Results.Count(r => r.Status == DiagnosticStatus.Pass)}, Warn={report.Results.Count(r => r.Status == DiagnosticStatus.Warn)}, Fail={report.Results.Count(r => r.Status == DiagnosticStatus.Fail)}, Other={report.Results.Count(r => r.Status is DiagnosticStatus.Info or DiagnosticStatus.Unknown or DiagnosticStatus.Skipped)}");
        lines.Add("");
        lines.Add("CHECK RESULTS");
        foreach (var result in report.Results)
            lines.Add($"[{result.Status}] {result.Category} - {result.Name}: {result.Detail}");

        return lines;
    }

    private static byte[] BuildPdf(IReadOnlyList<string> sourceLines)
    {
        const int linesPerPage = 54;
        var sanitized = sourceLines.Select(SanitizeAscii).SelectMany(WrapLine).ToList();
        if (sanitized.Count == 0)
            sanitized.Add("SysAdminX report contained no lines.");

        var pageCount = (int)Math.Ceiling(sanitized.Count / (double)linesPerPage);
        var objects = new Dictionary<int, string>();
        var pageRefs = new List<int>();

        objects[1] = "<< /Type /Catalog /Pages 2 0 R >>";
        objects[3] = "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>";

        for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
        {
            var pageObjectNumber = 4 + pageIndex * 2;
            var contentObjectNumber = pageObjectNumber + 1;
            pageRefs.Add(pageObjectNumber);

            var pageLines = sanitized.Skip(pageIndex * linesPerPage).Take(linesPerPage).ToList();
            var content = BuildPageContent(pageLines, pageIndex + 1, pageCount);
            var contentLength = Encoding.ASCII.GetByteCount(content);

            objects[pageObjectNumber] = $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 3 0 R >> >> /Contents {contentObjectNumber} 0 R >>";
            objects[contentObjectNumber] = $"<< /Length {contentLength} >>\nstream\n{content}endstream";
        }

        objects[2] = $"<< /Type /Pages /Kids [{string.Join(' ', pageRefs.Select(r => $"{r} 0 R"))}] /Count {pageRefs.Count} >>";

        var maxObject = objects.Keys.Max();
        using var ms = new MemoryStream();
        WriteAscii(ms, "%PDF-1.4\n% SysAdminX\n");

        var offsets = new long[maxObject + 1];
        for (var i = 1; i <= maxObject; i++)
        {
            offsets[i] = ms.Position;
            WriteAscii(ms, $"{i} 0 obj\n{objects[i]}\nendobj\n");
        }

        var xrefPosition = ms.Position;
        WriteAscii(ms, $"xref\n0 {maxObject + 1}\n");
        WriteAscii(ms, "0000000000 65535 f \n");
        for (var i = 1; i <= maxObject; i++)
            WriteAscii(ms, $"{offsets[i]:0000000000} 00000 n \n");

        WriteAscii(ms, $"trailer\n<< /Size {maxObject + 1} /Root 1 0 R >>\nstartxref\n{xrefPosition}\n%%EOF");
        return ms.ToArray();
    }

    private static string BuildPageContent(IReadOnlyList<string> lines, int pageNumber, int pageCount)
    {
        var sb = new StringBuilder();
        sb.AppendLine("BT");
        sb.AppendLine("/F1 10 Tf");
        sb.AppendLine("14 TL");
        sb.AppendLine("40 800 Td");

        foreach (var line in lines)
        {
            sb.Append('(');
            sb.Append(EscapePdf(line));
            sb.AppendLine(") Tj");
            sb.AppendLine("T*");
        }

        sb.AppendLine("ET");
        sb.AppendLine("BT");
        sb.AppendLine("/F1 8 Tf");
        sb.AppendLine("40 24 Td");
        sb.Append("(SysAdminX Diagnostics - Page ");
        sb.Append(pageNumber);
        sb.Append(" of ");
        sb.Append(pageCount);
        sb.AppendLine(") Tj");
        sb.AppendLine("ET");
        return sb.ToString();
    }

    private static IEnumerable<string> WrapLine(string line)
    {
        const int max = 98;
        if (line.Length <= max)
            return [line];

        var parts = new List<string>();
        var remaining = line;
        while (remaining.Length > max)
        {
            var split = remaining.LastIndexOf(' ', max);
            if (split < 30)
                split = max;
            parts.Add(remaining[..split].TrimEnd());
            remaining = remaining[split..].TrimStart();
        }
        if (remaining.Length > 0)
            parts.Add(remaining);
        return parts;
    }

    private static string EscapePdf(string value)
        => value.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    private static string SanitizeAscii(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            if (ch is >= ' ' and <= '~')
                builder.Append(ch);
            else if (char.IsWhiteSpace(ch))
                builder.Append(' ');
            else
                builder.Append('?');
        }
        return builder.ToString();
    }

    private static void WriteAscii(Stream stream, string text)
    {
        var bytes = Encoding.ASCII.GetBytes(text);
        stream.Write(bytes, 0, bytes.Length);
    }
}
