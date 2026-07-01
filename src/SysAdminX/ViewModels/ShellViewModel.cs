using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Input;
using SysAdminX.Core;
using SysAdminX.Services;
using System.Windows;
using SysAdminX.Modules.Settings.ViewModels;

namespace SysAdminX.ViewModels;

public sealed class ShellViewModel : ObservableObject
{
    private readonly IEnumerable<IModuleMetadata> _allModules;
    private readonly SettingsViewModel _settingsViewModel;
    private readonly AdminPrivilegeService _adminPrivilegeService;
    private IModuleMetadata? _selectedModule;
    private object? _currentViewModel;
    private string _moduleSearchText = string.Empty;
    private bool _isCommandPaletteVisible;

    public bool IsCommandPaletteVisible
    {
        get => _isCommandPaletteVisible;
        set
        {
            if (SetProperty(ref _isCommandPaletteVisible, value) && value)
            {
                CommandSearchText = "";
            }
        }
    }

    public ShellViewModel(IEnumerable<IModuleMetadata> modules, SettingsViewModel settingsViewModel, AdminPrivilegeService adminPrivilegeService, RollingFileLogger logger)
    {
        _allModules = modules;
        _settingsViewModel = settingsViewModel;
        _adminPrivilegeService = adminPrivilegeService;

        Modules = new ObservableCollection<IModuleMetadata>(_allModules.OrderBy(m => m.SortOrder).ThenBy(m => m.Title));
        ModulesView = CollectionViewSource.GetDefaultView(Modules);
        
        // Group by Category
        ModulesView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(IModuleMetadata.Category)));
        ModulesView.Filter = FilterModule;

        ToggleCommandPaletteCommand = new RelayCommand(() => IsCommandPaletteVisible = !IsCommandPaletteVisible);
        SelectCommandPaletteItemCommand = new RelayCommand((obj) => 
        {
            if (obj is IModuleMetadata m)
            {
                SelectedModule = m;
                IsCommandPaletteVisible = false;
            }
        });

        SettingsCommand = new RelayCommand(OpenSettings);
        RelaunchAsAdministratorCommand = new RelayCommand(RelaunchAsAdministrator, () => !IsRunningAsAdministrator);

        SelectedModule = Modules.FirstOrDefault();
        logger.Info("Shell initialized via DI.");
    }

    public ObservableCollection<IModuleMetadata> Modules { get; }
    public ICollectionView ModulesView { get; }
    private string _commandSearchText = "";
    
    public string CommandSearchText
    {
        get => _commandSearchText;
        set
        {
            if (SetProperty(ref _commandSearchText, value))
            {
                FilterCommands();
            }
        }
    }
    
    public ObservableCollection<IModuleMetadata> FilteredModules { get; } = new();

    public ICommand ToggleCommandPaletteCommand { get; }
    public ICommand SelectCommandPaletteItemCommand { get; }

    private void FilterCommands()
    {
        FilteredModules.Clear();
        if (string.IsNullOrWhiteSpace(CommandSearchText))
        {
            foreach (var m in Modules.Take(10))
            {
                FilteredModules.Add(m);
            }
        }
        else
        {
            var lower = CommandSearchText.ToLower();
            var results = Modules.Where(m => m.Title.ToLower().Contains(lower) || m.Description.ToLower().Contains(lower)).Take(10);
            foreach (var m in results)
            {
                FilteredModules.Add(m);
            }
        }
    }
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
        if (obj is not IModuleMetadata m) return false;
        return m.Title.Contains(ModuleSearchText, System.StringComparison.OrdinalIgnoreCase)
               || m.Description.Contains(ModuleSearchText, System.StringComparison.OrdinalIgnoreCase);
    }

    public bool IsRunningAsAdministrator => _adminPrivilegeService.IsRunningAsAdministrator;

    public string AdminStatusText => IsRunningAsAdministrator
        ? "SysAdminX is running with administrator privileges."
        : "Administrator mode is recommended for complete SMART, Windows Update, and protected WMI diagnostics.";

    public string AppTitle => "SysAdminX";
    public string AppSubtitle => "Portable Windows IT Admin Toolkit";

    public IModuleMetadata? SelectedModule
    {
        get => _selectedModule;
        set
        {
            if (SetProperty(ref _selectedModule, value) && value is not null)
                CurrentViewModel = value;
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
        if (_adminPrivilegeService.TryRelaunchAsAdministrator())
            Application.Current.Shutdown();
    }
}
