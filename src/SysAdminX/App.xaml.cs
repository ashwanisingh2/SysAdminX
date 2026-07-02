using System;
using System.IO;
using System.Linq;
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

        // Auto-register Services
        var serviceTypes = System.Reflection.Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.Namespace == "SysAdminX.Services" && t.Name.EndsWith("Service") && !t.GetInterfaces().Any(i => i.Name == "I" + t.Name) && !t.GetConstructors().Any(c => c.GetParameters().Any(p => p.ParameterType == typeof(string))));
            
        foreach (var service in serviceTypes)
        {
            services.AddSingleton(service);
        }

        // Register ReportCatalogService manually
        services.AddSingleton(provider => new ReportCatalogService(
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Reports"), 
            provider.GetRequiredService<RollingFileLogger>()));

        // Register CsvExportService manually
        services.AddSingleton(provider => new CsvExportService(
            provider.GetRequiredService<RollingFileLogger>()));
            
        // Register SysinternalsService manually
        services.AddSingleton(provider => new SysinternalsService(
            provider.GetRequiredService<RollingFileLogger>()));

        // Auto-register ViewModels (Modules)
        var moduleType = typeof(IModuleMetadata);
        var viewModels = System.Reflection.Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && moduleType.IsAssignableFrom(t) && t.Name.EndsWith("ViewModel") && t.Name != "PlaceholderModuleViewModel");
            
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
