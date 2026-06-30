namespace SysAdminX.Models;

public sealed class DiagnosticReport
{
    public DateTimeOffset Timestamp { get; set; } = DateTimeOffset.Now;
    public string MachineName { get; set; } = Environment.MachineName;
    public HealthSnapshot? HealthSnapshot { get; set; }
    public List<DiagnosticResult> Results { get; set; } = [];
    public string? HtmlReportPath { get; set; }
    public string? PdfReportPath { get; set; }
}
