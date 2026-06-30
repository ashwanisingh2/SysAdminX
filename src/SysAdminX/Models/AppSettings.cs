namespace SysAdminX.Models;

public sealed class AppSettings
{
    public bool OfflineMode { get; set; }
    public string Theme { get; set; } = "Dark";
    public string Language { get; set; } = "English";
    public bool SkipNetworkDiagnosticsInOfflineMode { get; set; } = true;
}
