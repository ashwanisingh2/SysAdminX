using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.StartupManager.ViewModels;

public sealed class StartupManagerViewModel : ObservableObject, IModuleMetadata
{
    private readonly StartupManagerService _service;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private string _statusMessage = "Startup entries load automatically. Disabling is reversible.";
    private StartupEntry? _selectedEntry;

    public StartupManagerViewModel(StartupManagerService service, RollingFileLogger logger)
    {
        _service = service;
        _logger = logger;
        Entries = [];
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
        EnableCommand = new RelayCommand(() => Toggle(true), () => SelectedEntry is { CanToggle: true, IsEnabled: false });
        DisableCommand = new RelayCommand(() => Toggle(false), () => SelectedEntry is { CanToggle: true, IsEnabled: true });
        _ = RefreshAsync();
    }

    public ObservableCollection<StartupEntry> Entries { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand EnableCommand { get; }
    public RelayCommand DisableCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set { if (SetProperty(ref _isBusy, value)) RefreshCommand.RaiseCanExecuteChanged(); }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    public StartupEntry? SelectedEntry
    {
        get => _selectedEntry;
        set
        {
            if (SetProperty(ref _selectedEntry, value))
            {
                EnableCommand.RaiseCanExecuteChanged();
                DisableCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private async Task RefreshAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Loading startup entries...";
            var entries = await _service.GetEntriesAsync();
            Entries.Clear();
            foreach (var e in entries) Entries.Add(e);
            StatusMessage = $"{Entries.Count} startup entries. {Entries.Count(e => !e.IsEnabled)} disabled.";
        }
        catch (Exception ex) { StatusMessage = $"Failed: {ex.Message}"; _logger.Error("Startup load failed.", ex); }
        finally { IsBusy = false; }
    }

    private void Toggle(bool enable)
    {
        if (SelectedEntry is null) return;
        var name = SelectedEntry.Name;
        if (_service.SetEnabled(SelectedEntry, enable))
        {
            StatusMessage = $"{(enable ? "Enabled" : "Disabled")} '{name}'.";
            EnableCommand.RaiseCanExecuteChanged();
            DisableCommand.RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(Entries));
            _ = RefreshAsync();
        }
        else
        {
            StatusMessage = $"Could not change '{name}'. Machine-level entries may need administrator rights.";
        }
    }

    public string Id => "StartupManager";
    public string Title => "StartupManager";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "StartupManager module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
