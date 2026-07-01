using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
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
using SysAdminX.Modules.SystemCleanup.ViewModels;
using SysAdminX.Modules.StartupManager.ViewModels;
using SysAdminX.Modules.ProcessMonitor.ViewModels;
using SysAdminX.Modules.HardwareInventory.ViewModels;
using SysAdminX.Modules.HealthScore.ViewModels;
using System.Windows;

namespace SysAdminX.ViewModels;

public sealed class ShellViewModel : ObservableObject
{
    private readonly AppServices _services;
    private readonly SettingsViewModel _settingsViewModel;
    private ModuleDefinition? _selectedModule;
    private object? _currentViewModel;
    private string _moduleSearchText = string.Empty;

    public ShellViewModel(AppServices services)
    {
        _services = services;
        Modules = [];
        _settingsViewModel = new SettingsViewModel(services.SettingsService, services.ThemeService, services.AdminPrivilegeService, services.DiagnosticsReportWriter.ReportsDirectory, services.Logger);
        SettingsCommand = new RelayCommand(OpenSettings);
        RelaunchAsAdministratorCommand = new RelayCommand(RelaunchAsAdministrator, () => !IsRunningAsAdministrator);

        RegisterModules(services);

        ModulesView = CollectionViewSource.GetDefaultView(Modules);
        ModulesView.Filter = FilterModule;

        SelectedModule = Modules.FirstOrDefault();
        services.Logger.Info("Shell initialized.");
    }

    public ObservableCollection<ModuleDefinition> Modules { get; }
    public ICollectionView ModulesView { get; }
    public RelayCommand SettingsCommand { get; }
    public RelayCommand RelaunchAsAdministratorCommand { get; }

    public string ModuleSearchText
    {
        get => _moduleSearchText;
        set
        {
            if (SetProperty(ref _moduleSearchText, value))
                ModulesView.Refresh();
        }
    }

    private bool FilterModule(object obj)
    {
        if (string.IsNullOrWhiteSpace(ModuleSearchText)) return true;
        if (obj is not ModuleDefinition m) return false;
        return m.Title.Contains(ModuleSearchText, StringComparison.OrdinalIgnoreCase)
               || m.Description.Contains(ModuleSearchText, StringComparison.OrdinalIgnoreCase);
    }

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

        Modules.Add(new ModuleDefinition("Network", "\uE968", new NetworkViewModel(services.NetworkService, services.Logger), "Adapters, ping, DNS, traceroute, and port scan."));
        Modules.Add(new ModuleDefinition("Active Directory", "\uE77B", new ActiveDirectoryViewModel(services.ActiveDirectoryService, services.Logger), "Search domain users, groups, and computers."));
        Modules.Add(new ModuleDefinition("Microsoft 365", "\uE774", new Microsoft365ViewModel(services.Microsoft365Service, services.Logger), "Admin portal shortcuts and PowerShell connection snippets."));
        Modules.Add(new ModuleDefinition("Software Manager", "\uE74C", new SoftwareManagerViewModel(services.SoftwareManagerService, services.CsvExportService, services.Logger), "Installed software inventory with uninstall and CSV export."));
        Modules.Add(new ModuleDefinition("Backup", "\uE777", new BackupViewModel(services.BackupService, services.Logger), "Folder backup to files or a timestamped ZIP."));
        Modules.Add(new ModuleDefinition("Monitoring", "\uE9D2", new MonitoringViewModel(services.MonitoringService, services.Logger), "Live CPU, memory, and disk activity with history."));
        Modules.Add(new ModuleDefinition("System Cleanup", "\uE74D", new SystemCleanupViewModel(services.CleanupService, services.Logger), "Scan and safely reclaim disk space (temp, caches, Recycle Bin)."));
        Modules.Add(new ModuleDefinition("Health Score", "\uEC0F", new HealthScoreViewModel(services.HealthScoreService, services.Logger), "One combined 0-100 system health score with suggestions."));
        Modules.Add(new ModuleDefinition("Startup Manager", "\uE7B8", new StartupManagerViewModel(services.StartupManagerService, services.Logger), "Enable/disable startup programs (reversible)."));
        Modules.Add(new ModuleDefinition("Process Monitor", "\uE9D9", new ProcessMonitorViewModel(services.ProcessMonitorService, services.Logger), "Live processes with CPU/memory and end-task."));
        Modules.Add(new ModuleDefinition("Hardware Inventory", "\uE950", new HardwareInventoryViewModel(services.HardwareInventoryService, services.CsvExportService, services.Logger), "CPU, GPU, RAM, motherboard, BIOS, disks — with CSV export."));
        Modules.Add(new ModuleDefinition("Security", "\uE72E", new SecurityViewModel(services.SecurityService, services.CsvExportService, services.Logger), "Firewall, local admins, shares, services, BitLocker, UAC, RDP."));
        Modules.Add(new ModuleDefinition("Reporting", "\uE9F9", new ReportingViewModel(services.ReportCatalogService, services.Logger), "Phase 2-ready reports center placeholder."));
        Modules.Add(new ModuleDefinition("AI Assistant", "\uEA80", new AiAssistantViewModel(services.AiAssistantService, services.SettingsService, services.GeminiService, services.OllamaService, services.Logger), "Offline + optional Gemini/Ollama online AI."));
        Modules.Add(new ModuleDefinition("Sysinternals", "\uE756", new SysinternalsViewModel(services.SysinternalsService, services.SettingsService, services.Logger), "Launch or download Sysinternals tools."));
        Modules.Add(new ModuleDefinition("Winget", "\uE896", new WingetViewModel(services.WingetService, services.CsvExportService, services.Logger), "Installed apps, upgrades, search, and one-click upgrade."));
        Modules.Add(new ModuleDefinition("Portable Tools", "\uE8B7", new PortableToolsViewModel(services.PortableToolsService, services.Logger), "One-click launch of built-in Windows admin utilities."));
        Modules.Add(new ModuleDefinition("Remote Support", "\uE8AF", new RemoteSupportViewModel(services.RemoteSupportService, services.Logger), "Launch built-in Windows remote and management tools."));

        Modules.Add(new ModuleDefinition(
            "Live Diagnostics",
            "\uE9D9",
            new LiveDiagnosticsViewModel(services.LiveDiagnosticsService, services.PdfReportWriter, services.DiagnosticsReportWriter.ReportsDirectory, services.Logger),
            "One-click diagnostics with HTML/PDF reporting."));
    }
}
