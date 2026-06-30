namespace SysAdminX.Models;

public enum DiagnosticStatus
{
    Pass,
    Warn,
    Fail,
    Info,
    Skipped,
    Unknown
}

public sealed class DiagnosticResult
{
    public string Category { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DiagnosticStatus Status { get; set; }
    public string StatusText => Status.ToString();
    public string Detail { get; set; } = string.Empty;
}
