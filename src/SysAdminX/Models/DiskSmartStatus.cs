namespace SysAdminX.Models;

public sealed class DiskSmartStatus
{
    public string DiskName { get; set; } = string.Empty;
    public DiagnosticStatus Status { get; set; } = DiagnosticStatus.Unknown;
    public string Detail { get; set; } = string.Empty;
}
