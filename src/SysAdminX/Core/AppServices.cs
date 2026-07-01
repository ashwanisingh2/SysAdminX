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
        NetworkService = new NetworkService(Logger);
        WingetService = new WingetService(Logger);
        SecurityService = new SecurityService(Logger);
        SysinternalsService = new SysinternalsService(Logger);
        GeminiService = new GeminiService(Logger);
        OllamaService = new OllamaService(Logger);
        AiAssistantService = new AiAssistantService(Logger, SettingsService, GeminiService, OllamaService);
        CsvExportService = new CsvExportService(Logger);
        SoftwareManagerService = new SoftwareManagerService(Logger);
        BackupService = new BackupService(Logger);
        MonitoringService = new MonitoringService(Logger);
        ActiveDirectoryService = new ActiveDirectoryService(Logger);
        RemoteSupportService = new RemoteSupportService(Logger);
        Microsoft365Service = new Microsoft365Service(Logger, SettingsService);
        PortableToolsService = new PortableToolsService(Logger);
        CleanupService = new CleanupService(Logger);
        StartupManagerService = new StartupManagerService(Logger);
        ProcessMonitorService = new ProcessMonitorService(Logger);
        HardwareInventoryService = new HardwareInventoryService(Logger);
        HealthScoreService = new HealthScoreService(WindowsHealthService, DiskHealthService, Logger);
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
    public NetworkService NetworkService { get; }
    public WingetService WingetService { get; }
    public SecurityService SecurityService { get; }
    public SysinternalsService SysinternalsService { get; }
    public GeminiService GeminiService { get; }
    public OllamaService OllamaService { get; }
    public AiAssistantService AiAssistantService { get; }
    public CsvExportService CsvExportService { get; }
    public SoftwareManagerService SoftwareManagerService { get; }
    public BackupService BackupService { get; }
    public MonitoringService MonitoringService { get; }
    public ActiveDirectoryService ActiveDirectoryService { get; }
    public RemoteSupportService RemoteSupportService { get; }
    public Microsoft365Service Microsoft365Service { get; }
    public PortableToolsService PortableToolsService { get; }
    public CleanupService CleanupService { get; }
    public StartupManagerService StartupManagerService { get; }
    public ProcessMonitorService ProcessMonitorService { get; }
    public HardwareInventoryService HardwareInventoryService { get; }
    public HealthScoreService HealthScoreService { get; }

    public static AppServices Initialize()
    {
        Current = new AppServices();
        Current.ThemeService.ApplyTheme(Current.SettingsService.Settings.Theme);
        Current.Logger.Info("SysAdminX services initialized.");
        return Current;
    }
}
