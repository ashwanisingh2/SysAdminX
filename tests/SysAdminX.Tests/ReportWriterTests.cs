using SysAdminX.Models;
using SysAdminX.Services;
using Xunit;

namespace SysAdminX.Tests;

public sealed class ReportWriterTests
{
    [Fact]
    public void HtmlAndPdfWriters_CreateReportFiles()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "SysAdminX.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);

        try
        {
            var logger = new RollingFileLogger(tempRoot);
            var htmlWriter = new DiagnosticsReportWriter(logger, tempRoot);
            var pdfWriter = new PdfReportWriter(logger, tempRoot);
            var report = CreateSampleReport();

            var htmlPath = htmlWriter.WriteHtml(report);
            report.HtmlReportPath = htmlPath;
            var pdfPath = pdfWriter.WritePdf(report);

            Assert.True(File.Exists(htmlPath));
            Assert.True(new FileInfo(htmlPath).Length > 0);
            Assert.Contains("SysAdminX Live Diagnostics Report", File.ReadAllText(htmlPath));
            Assert.True(File.Exists(pdfPath));
            Assert.True(new FileInfo(pdfPath).Length > 0);
        }
        finally
        {
            try { Directory.Delete(tempRoot, recursive: true); } catch { }
        }
    }

    private static DiagnosticReport CreateSampleReport()
        => new()
        {
            MachineName = "TEST-PC",
            Timestamp = DateTimeOffset.Now,
            HealthSnapshot = new HealthSnapshot
            {
                CpuUsagePercent = 12,
                TotalMemoryBytes = 16UL * 1024 * 1024 * 1024,
                FreeMemoryBytes = 8UL * 1024 * 1024 * 1024,
                OsCaption = "Windows Test",
                OsVersion = "10.0",
                OsBuildNumber = "22631",
                Uptime = TimeSpan.FromHours(5),
                PendingWindowsUpdates = 0,
                Drives =
                [
                    new DriveHealthInfo { Name = @"C:\", Label = "System", TotalBytes = 1000, FreeBytes = 500 }
                ],
                StartupApps =
                [
                    new StartupAppInfo { Name = "TestStartup", Location = "HKCU", User = "Test", Command = "test.exe" }
                ]
            },
            Results =
            [
                new DiagnosticResult { Category = "Test", Name = "Pass", Status = DiagnosticStatus.Pass, Detail = "OK" },
                new DiagnosticResult { Category = "Test", Name = "Warn", Status = DiagnosticStatus.Warn, Detail = "Warning" },
                new DiagnosticResult { Category = "Test", Name = "Skipped", Status = DiagnosticStatus.Skipped, Detail = "Skipped" }
            ]
        };
}
