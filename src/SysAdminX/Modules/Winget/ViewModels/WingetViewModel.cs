using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.Winget.ViewModels;

public sealed class WingetViewModel : ObservableObject, IModuleMetadata
{
    private readonly WingetService _wingetService;
    private readonly CsvExportService _csvExport;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private bool _wingetAvailable = true;
    private string _statusMessage = "Checking winget availability...";
    private string _searchQuery = string.Empty;
    private WingetPackage? _selectedPackage;

    public WingetViewModel(WingetService wingetService, CsvExportService csvExport, RollingFileLogger logger)
    {
        _wingetService = wingetService;
        _csvExport = csvExport;
        _logger = logger;
        Packages = [];

        LoadInstalledCommand = new AsyncRelayCommand(LoadInstalledAsync, () => !IsBusy && WingetAvailable);
        CheckUpgradesCommand = new AsyncRelayCommand(CheckUpgradesAsync, () => !IsBusy && WingetAvailable);
        SearchCommand = new AsyncRelayCommand(SearchAsync, () => !IsBusy && WingetAvailable);
        UpgradeSelectedCommand = new AsyncRelayCommand(UpgradeSelectedAsync, () => !IsBusy && WingetAvailable && SelectedPackage is not null);
        UpgradeAllCommand = new AsyncRelayCommand(UpgradeAllAsync, () => !IsBusy && WingetAvailable);
        ExportCsvCommand = new RelayCommand(ExportCsv, () => Packages.Count > 0);

        _ = InitializeAsync();
    }

    public ObservableCollection<WingetPackage> Packages { get; }

    public AsyncRelayCommand LoadInstalledCommand { get; }
    public AsyncRelayCommand CheckUpgradesCommand { get; }
    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand UpgradeSelectedCommand { get; }
    public AsyncRelayCommand UpgradeAllCommand { get; }
    public RelayCommand ExportCsvCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
                RaiseAll();
        }
    }

    public bool WingetAvailable
    {
        get => _wingetAvailable;
        private set { if (SetProperty(ref _wingetAvailable, value)) RaiseAll(); }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string SearchQuery { get => _searchQuery; set => SetProperty(ref _searchQuery, value); }

    public WingetPackage? SelectedPackage
    {
        get => _selectedPackage;
        set { if (SetProperty(ref _selectedPackage, value)) UpgradeSelectedCommand.RaiseCanExecuteChanged(); }
    }

    private void RaiseAll()
    {
        LoadInstalledCommand.RaiseCanExecuteChanged();
        CheckUpgradesCommand.RaiseCanExecuteChanged();
        SearchCommand.RaiseCanExecuteChanged();
        UpgradeSelectedCommand.RaiseCanExecuteChanged();
        UpgradeAllCommand.RaiseCanExecuteChanged();
        ExportCsvCommand.RaiseCanExecuteChanged();
    }

    private async Task InitializeAsync()
    {
        WingetAvailable = await _wingetService.IsAvailableAsync();
        StatusMessage = WingetAvailable
            ? "winget is available. Load installed apps or check for upgrades."
            : "winget was not found. Install 'App Installer' from the Microsoft Store to enable this module.";
    }

    private async Task LoadInstalledAsync()
    {
        await RunAsync("Loading installed packages...", async () =>
        {
            var list = await _wingetService.GetInstalledAsync();
            Fill(list);
            return $"Loaded {list.Count} installed package(s).";
        });
    }

    private async Task CheckUpgradesAsync()
    {
        await RunAsync("Checking for upgrades...", async () =>
        {
            var list = await _wingetService.GetUpgradesAsync();
            Fill(list);
            return $"{list.Count} package(s) have upgrades available.";
        });
    }

    private async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
        {
            StatusMessage = "Enter a search term first.";
            return;
        }
        await RunAsync($"Searching for '{SearchQuery}'...", async () =>
        {
            var list = await _wingetService.SearchAsync(SearchQuery);
            Fill(list);
            return $"Found {list.Count} result(s) for '{SearchQuery}'.";
        });
    }

    private async Task UpgradeSelectedAsync()
    {
        if (SelectedPackage is null) return;
        var id = SelectedPackage.Id;
        await RunAsync($"Upgrading {SelectedPackage.DisplayName}...", async () =>
        {
            var result = await _wingetService.UpgradeAsync(id);
            return result.Success ? $"Upgraded {id} successfully." : $"Upgrade failed for {id}. Check logs.";
        });
    }

    private async Task UpgradeAllAsync()
    {
        await RunAsync("Upgrading all packages (this may take a while)...", async () =>
        {
            var result = await _wingetService.UpgradeAllAsync();
            return result.Success ? "All upgrades completed." : "Upgrade all finished with errors. Check logs.";
        });
    }

    private async Task RunAsync(string startMessage, Func<Task<string>> action)
    {
        try
        {
            IsBusy = true;
            StatusMessage = startMessage;
            StatusMessage = await action();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Operation failed: {ex.Message}";
            _logger.Error("Winget operation failed.", ex);
        }
        finally { IsBusy = false; }
    }

    private void Fill(IEnumerable<WingetPackage> packages)
    {
        Packages.Clear();
        foreach (var p in packages) Packages.Add(p);
        ExportCsvCommand.RaiseCanExecuteChanged();
    }

    private void ExportCsv()
    {
        var path = _csvExport.Export(Packages, "WingetPackages",
            ["Name", "Id", "InstalledVersion", "AvailableVersion", "Source"]);
        StatusMessage = path is null
            ? "CSV export failed. Check logs."
            : $"Exported {Packages.Count} package(s) to {path}";
        if (path is not null) _csvExport.OpenFile(path);
    }

    public string Id => "Winget";
    public string Title => "Winget";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "Winget module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
