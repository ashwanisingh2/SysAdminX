using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using SysAdminX.Core;
using SysAdminX.Services;
using SysAdminX.ViewModels;
using SysAdminX.Modules.Settings.ViewModels;
using SysAdminX.Modules.LiveDiagnostics.ViewModels;

namespace SysAdminX;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        RegisterGlobalExceptionHandlers();

        var shellViewModel = Services.GetRequiredService<ShellViewModel>();
        var window = new MainWindow { DataContext = shellViewModel };
        window.Show();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // ── Legacy service container: single source of truth for all concrete
        //    service instances. We forward each instance into DI so ViewModels
        //    share the exact same instances (no duplicates, no reflection guesswork).
        var app = AppServices.Initialize();
        services.AddSingleton(app);

        var reportsDirectory = app.DiagnosticsReportWriter.ReportsDirectory;

        // Forward every concrete service instance.
        services.AddSingleton(app.Logger);
        services.AddSingleton(app.SettingsService);
        services.AddSingleton(app.AdminPrivilegeService);
        services.AddSingleton(app.ThemeService);
        services.AddSingleton(app.WindowsHealthService);
        services.AddSingleton(app.DiskHealthService);
        services.AddSingleton(app.DiagnosticsReportWriter);
        services.AddSingleton(app.PdfReportWriter);
        services.AddSingleton(app.ReportCatalogService);
        services.AddSingleton(app.LiveDiagnosticsService);
        services.AddSingleton(app.NetworkService);
        services.AddSingleton(app.WingetService);
        services.AddSingleton(app.SecurityService);
        services.AddSingleton(app.SysinternalsService);
        services.AddSingleton(app.GeminiService);
        services.AddSingleton(app.OllamaService);
        services.AddSingleton(app.AiAssistantService);
        services.AddSingleton(app.CsvExportService);
        services.AddSingleton(app.SoftwareManagerService);
        services.AddSingleton(app.BackupService);
        services.AddSingleton(app.MonitoringService);
        services.AddSingleton(app.ActiveDirectoryService);
        services.AddSingleton(app.RemoteSupportService);
        services.AddSingleton(app.Microsoft365Service);
        services.AddSingleton(app.PortableToolsService);
        services.AddSingleton(app.CleanupService);
        services.AddSingleton(app.StartupManagerService);
        services.AddSingleton(app.ProcessMonitorService);
        services.AddSingleton(app.HardwareInventoryService);
        services.AddSingleton(app.HealthScoreService);

        // ── New v2.0 support services (interface-based).
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<ICredentialVault, CredentialVault>();
        services.AddSingleton<ILocalizationService, LocalizationService>();
        services.AddSingleton<IInventoryCache, InventoryCacheService>();
        services.AddSingleton<IScriptRunnerService, ScriptRunnerService>();

        // ── Settings (needs a string reportsDirectory → explicit factory).
        services.AddSingleton(sp => new SettingsViewModel(
            sp.GetRequiredService<SettingsService>(),
            sp.GetRequiredService<AppThemeService>(),
            sp.GetRequiredService<AdminPrivilegeService>(),
            reportsDirectory,
            sp.GetRequiredService<RollingFileLogger>()));

        // ── Auto-register module ViewModels (IModuleMetadata). ViewModels whose
        //    constructors need special values are registered explicitly below and
        //    excluded here.
        var moduleType = typeof(IModuleMetadata);
        var specialCtor = new[] { "SettingsViewModel", "LiveDiagnosticsViewModel", "PlaceholderModuleViewModel" };

        var viewModels = System.Reflection.Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract
                        && moduleType.IsAssignableFrom(t)
                        && t.Name.EndsWith("ViewModel")
                        && !specialCtor.Contains(t.Name));

        foreach (var vm in viewModels)
            services.AddSingleton(moduleType, vm);

        // LiveDiagnostics is a module but needs the reports directory string.
        services.AddSingleton<IModuleMetadata>(sp => new LiveDiagnosticsViewModel(
            sp.GetRequiredService<LiveDiagnosticsService>(),
            sp.GetRequiredService<PdfReportWriter>(),
            reportsDirectory,
            sp.GetRequiredService<RollingFileLogger>()));

        services.AddSingleton<ShellViewModel>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppServices.Current?.Logger.Info("SysAdminX exited.");
        base.OnExit(e);
    }

    private void RegisterGlobalExceptionHandlers()
    {
        var logger = Services.GetService<RollingFileLogger>();

        DispatcherUnhandledException += (_, args) =>
        {
            logger?.Error("Unhandled UI exception.", args.Exception);
            MessageBox.Show(
                $"SysAdminX encountered an error but will keep running.\n\n{args.Exception.Message}",
                "SysAdminX Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            args.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                logger?.Error("Unhandled app-domain exception.", ex);
            else
                logger?.Error($"Unhandled app-domain exception object: {args.ExceptionObject}");
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            logger?.Error("Unobserved task exception.", args.Exception);
            args.SetObserved();
        };
    }
}
