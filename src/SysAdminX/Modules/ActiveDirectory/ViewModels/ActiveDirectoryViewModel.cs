using SysAdminX.Core;
using System.Collections.ObjectModel;
using System.Runtime.Versioning;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.ActiveDirectory.ViewModels;

[SupportedOSPlatform("windows")]
public sealed class ActiveDirectoryViewModel : ObservableObject, IModuleMetadata
{
    private readonly ActiveDirectoryService _service;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private bool _isDomainJoined;
    private string _domainName = "--";
    private string _forestName = "--";
    private string _dcSummary = "--";
    private string _statusMessage = "Checking domain membership...";
    private string _searchTerm = string.Empty;
    private int _selectedTypeIndex;

    public ActiveDirectoryViewModel(ActiveDirectoryService service, RollingFileLogger logger)
    {
        _service = service;
        _logger = logger;
        Results = [];
        ObjectTypes = ["Users", "Groups", "Computers"];
        SearchCommand = new AsyncRelayCommand(SearchAsync, () => !IsBusy && IsDomainJoined);
        RefreshEnvCommand = new AsyncRelayCommand(LoadEnvironmentAsync, () => !IsBusy);
        _ = LoadEnvironmentAsync();
    }

    public ObservableCollection<AdObject> Results { get; }
    public ObservableCollection<string> ObjectTypes { get; }
    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand RefreshEnvCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                SearchCommand.RaiseCanExecuteChanged();
                RefreshEnvCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsDomainJoined
    {
        get => _isDomainJoined;
        private set { if (SetProperty(ref _isDomainJoined, value)) SearchCommand.RaiseCanExecuteChanged(); }
    }

    public string DomainName { get => _domainName; private set => SetProperty(ref _domainName, value); }
    public string ForestName { get => _forestName; private set => SetProperty(ref _forestName, value); }
    public string DcSummary { get => _dcSummary; private set => SetProperty(ref _dcSummary, value); }
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string SearchTerm { get => _searchTerm; set => SetProperty(ref _searchTerm, value); }
    public int SelectedTypeIndex { get => _selectedTypeIndex; set => SetProperty(ref _selectedTypeIndex, value); }

    private async Task LoadEnvironmentAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Checking Active Directory environment...";
            var env = await _service.GetEnvironmentAsync();
            IsDomainJoined = env.IsDomainJoined;
            if (env.IsDomainJoined)
            {
                DomainName = env.DomainName;
                ForestName = env.ForestName;
                DcSummary = env.DcSummary;
                StatusMessage = $"Connected to {env.DomainName}. Search users, groups, or computers.";
            }
            else
            {
                DomainName = ForestName = DcSummary = "Not available";
                StatusMessage = env.Message;
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed: {ex.Message}";
        }
        finally { IsBusy = false; }
    }

    private async Task SearchAsync()
    {
        try
        {
            IsBusy = true;
            Results.Clear();
            var type = SelectedTypeIndex switch
            {
                1 => AdObjectType.Group,
                2 => AdObjectType.Computer,
                _ => AdObjectType.User
            };
            StatusMessage = $"Searching {ObjectTypes[SelectedTypeIndex]} for '{SearchTerm}'...";
            var results = await _service.SearchAsync(SearchTerm, type);
            foreach (var r in results) Results.Add(r);
            StatusMessage = $"Found {Results.Count} {ObjectTypes[SelectedTypeIndex].ToLowerInvariant()}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Search failed: {ex.Message}";
            _logger.Error("AD search failed.", ex);
        }
        finally { IsBusy = false; }
    }

    public string Id => "ActiveDirectory";
    public string Title => "ActiveDirectory";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "ActiveDirectory module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
