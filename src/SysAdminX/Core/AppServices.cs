using SysAdminX.Services;

namespace SysAdminX.Core;

public sealed class AppServices
{
    public static AppServices Current { get; private set; } = null!;

    private AppServices()
    {
        Logger = new RollingFileLogger();
        SettingsService = new SettingsService(Logger);
        AdminPrivilegeService = new AdminPrivilegeService(Logger);
        ThemeService = new AppThemeService(Logger);
        WindowsHealthService = new WindowsHealthService(Logger);
        DiskHealthService = new DiskHealthService(Logger);
        DiagnosticsReportWriter = new DiagnosticsReportWriter(Logger);
        PdfReportWriter = new PdfReportWriter(Logger);
        ReportCatalogService = new ReportCatalogService(DiagnosticsReportWriter.ReportsDirectory, Logger);
        LiveDiagnosticsService = new LiveDiagnosticsService(WindowsHealthService, DiskHealthService, DiagnosticsReportWriter, SettingsService, Logger);
    }

    public RollingFileLogger Logger { get; }
    public SettingsService SettingsService { get; }
    public AdminPrivilegeService AdminPrivilegeService { get; }
    public AppThemeService ThemeService { get; }
    public WindowsHealthService WindowsHealthService { get; }
    public DiskHealthService DiskHealthService { get; }
    public DiagnosticsReportWriter DiagnosticsReportWriter { get; }
    public PdfReportWriter PdfReportWriter { get; }
    public ReportCatalogService ReportCatalogService { get; }
    public LiveDiagnosticsService LiveDiagnosticsService { get; }

    public static AppServices Initialize()
    {
        Current = new AppServices();
        Current.ThemeService.ApplyTheme(Current.SettingsService.Settings.Theme);
        Current.Logger.Info("SysAdminX services initialized.");
        return Current;
    }
}
