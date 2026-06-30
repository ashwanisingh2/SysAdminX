using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Models;
using SysAdminX.Modules.LiveDiagnostics.ViewModels;
using SysAdminX.Modules.Settings.ViewModels;
using SysAdminX.Modules.WindowsHealth.ViewModels;
using SysAdminX.Modules.Network.ViewModels;
using SysAdminX.Modules.ActiveDirectory.ViewModels;
using SysAdminX.Modules.Microsoft365.ViewModels;
using SysAdminX.Modules.SoftwareManager.ViewModels;
using SysAdminX.Modules.Backup.ViewModels;
using SysAdminX.Modules.Monitoring.ViewModels;
using SysAdminX.Modules.Security.ViewModels;
using SysAdminX.Modules.Reporting.ViewModels;
using SysAdminX.Modules.AiAssistant.ViewModels;
using SysAdminX.Modules.Sysinternals.ViewModels;
using SysAdminX.Modules.Winget.ViewModels;
using SysAdminX.Modules.PortableTools.ViewModels;
using SysAdminX.Modules.RemoteSupport.ViewModels;
using System.Windows;

namespace SysAdminX.ViewModels;

public sealed class ShellViewModel : ObservableObject
{
    private readonly AppServices _services;
    private readonly SettingsViewModel _settingsViewModel;
    private ModuleDefinition? _selectedModule;
    private object? _currentViewModel;

    public ShellViewModel(AppServices services)
    {
        _services = services;
        Modules = [];
        _settingsViewModel = new SettingsViewModel(services.SettingsService, services.ThemeService, services.AdminPrivilegeService, services.DiagnosticsReportWriter.ReportsDirectory, services.Logger);
        SettingsCommand = new RelayCommand(OpenSettings);
        RelaunchAsAdministratorCommand = new RelayCommand(RelaunchAsAdministrator, () => !IsRunningAsAdministrator);

        RegisterModules(services);
        SelectedModule = Modules.FirstOrDefault();
        services.Logger.Info("Shell initialized.");
    }

    public ObservableCollection<ModuleDefinition> Modules { get; }
    public RelayCommand SettingsCommand { get; }
    public RelayCommand RelaunchAsAdministratorCommand { get; }

    public bool IsRunningAsAdministrator => _services.AdminPrivilegeService.IsRunningAsAdministrator;

    public string AdminStatusText => IsRunningAsAdministrator
        ? "SysAdminX is running with administrator privileges."
        : "Administrator mode is recommended for complete SMART, Windows Update, and protected WMI diagnostics.";

    public string AppTitle => "SysAdminX";
    public string AppSubtitle => "Portable Windows IT Admin Toolkit";

    public ModuleDefinition? SelectedModule
    {
        get => _selectedModule;
        set
        {
            if (SetProperty(ref _selectedModule, value) && value is not null)
                CurrentViewModel = value.ViewModel;
        }
    }

    public object? CurrentViewModel
    {
        get => _currentViewModel;
        private set => SetProperty(ref _currentViewModel, value);
    }

    private void OpenSettings()
    {
        SelectedModule = null;
        CurrentViewModel = _settingsViewModel;
    }

    private void RelaunchAsAdministrator()
    {
        if (_services.AdminPrivilegeService.TryRelaunchAsAdministrator())
            Application.Current.Shutdown();
    }

    private void RegisterModules(AppServices services)
    {
        Modules.Add(new ModuleDefinition(
            "Windows Health",
            "\uE9D9",
            new WindowsHealthViewModel(services.WindowsHealthService, services.Logger),
            "Live WMI-based endpoint health overview."));

        Modules.Add(new ModuleDefinition("Network", "\uE968", new NetworkViewModel(), "Phase 2-ready networking tools placeholder."));
        Modules.Add(new ModuleDefinition("Active Directory", "\uE77B", new ActiveDirectoryViewModel(), "Phase 2-ready AD administration placeholder."));
        Modules.Add(new ModuleDefinition("Microsoft 365", "\uE774", new Microsoft365ViewModel(), "Phase 2-ready Microsoft 365 administration placeholder."));
        Modules.Add(new ModuleDefinition("Software Manager", "\uE74C", new SoftwareManagerViewModel(), "Phase 2-ready software inventory and deployment placeholder."));
        Modules.Add(new ModuleDefinition("Backup", "\uE777", new BackupViewModel(), "Phase 2-ready backup management placeholder."));
        Modules.Add(new ModuleDefinition("Monitoring", "\uE9D2", new MonitoringViewModel(), "Phase 2-ready monitoring dashboard placeholder."));
        Modules.Add(new ModuleDefinition("Security", "\uE72E", new SecurityViewModel(), "Phase 2-ready security toolkit placeholder."));
        Modules.Add(new ModuleDefinition("Reporting", "\uE9F9", new ReportingViewModel(services.ReportCatalogService, services.Logger), "Phase 2-ready reports center placeholder."));
        Modules.Add(new ModuleDefinition("AI Assistant", "\uEA80", new AiAssistantViewModel(), "Phase 2-ready AI assistant placeholder; respects Offline Mode."));
        Modules.Add(new ModuleDefinition("Sysinternals", "\uE756", new SysinternalsViewModel(), "Phase 2-ready Sysinternals launcher placeholder."));
        Modules.Add(new ModuleDefinition("Winget", "\uE896", new WingetViewModel(), "Phase 2-ready Winget package operations placeholder."));
        Modules.Add(new ModuleDefinition("Portable Tools", "\uE8B7", new PortableToolsViewModel(), "Phase 2-ready portable tool catalog placeholder."));
        Modules.Add(new ModuleDefinition("Remote Support", "\uE8AF", new RemoteSupportViewModel(), "Phase 2-ready remote assistance placeholder."));

        Modules.Add(new ModuleDefinition(
            "Live Diagnostics",
            "\uE9D9",
            new LiveDiagnosticsViewModel(services.LiveDiagnosticsService, services.PdfReportWriter, services.DiagnosticsReportWriter.ReportsDirectory, services.Logger),
            "One-click diagnostics with HTML/PDF reporting."));
    }
}
