using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using SysAdminX.Core;
using SysAdminX.Services;
using SysAdminX.ViewModels;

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
        var window = new MainWindow
        {
            DataContext = shellViewModel
        };
        window.Show();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // Core services
        services.AddSingleton<RollingFileLogger>();
        services.AddSingleton<SettingsService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<ICredentialVault, CredentialVault>();
        services.AddSingleton<ILocalizationService, LocalizationService>();

        // We will register more services here as they are converted
        // Placeholder for legacy AppServices
        var legacyServices = AppServices.Initialize();
        services.AddSingleton(legacyServices);
        
        services.AddSingleton<IInventoryCache, InventoryCacheService>();
        services.AddSingleton<IScriptRunnerService, ScriptRunnerService>();
        
        // Forward legacy instances into DI temporarily
        services.AddSingleton(legacyServices.AdminPrivilegeService);
        services.AddSingleton(legacyServices.Logger);
        services.AddSingleton(legacyServices.SettingsService);
        services.AddSingleton(legacyServices.ThemeService);
        services.AddSingleton(legacyServices.DiagnosticsReportWriter);

        // Auto-register ViewModels (Modules)
        var moduleType = typeof(IModuleMetadata);
        var viewModels = System.Reflection.Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && moduleType.IsAssignableFrom(t) && t.Name.EndsWith("ViewModel"));
            
        foreach (var vm in viewModels)
        {
            if (vm.Name == "SettingsViewModel")
            {
                services.AddSingleton(vm);
            }
            else
            {
                services.AddSingleton(moduleType, vm);
            }
        }

        // ViewModels
        services.AddSingleton<ShellViewModel>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        // ... cleanup
        base.OnExit(e);
    }

    private void RegisterGlobalExceptionHandlers()
    {
        // Similar to before but using Services.GetRequiredService<RollingFileLogger>()
    }
}
