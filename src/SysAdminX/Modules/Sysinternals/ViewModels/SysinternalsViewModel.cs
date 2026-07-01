using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.Sysinternals.ViewModels;

public sealed class SysinternalsViewModel : ObservableObject, IModuleMetadata
{
    private readonly SysinternalsService _service;
    private readonly SettingsService _settingsService;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private string _statusMessage = "Loading Sysinternals tool catalog...";
    private SysinternalsToolStatus? _selectedTool;

    public SysinternalsViewModel(SysinternalsService service, SettingsService settingsService, RollingFileLogger logger)
    {
        _service = service;
        _settingsService = settingsService;
        _logger = logger;
        Tools = [];

        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
        LaunchCommand = new RelayCommand(Launch, () => SelectedTool is { IsAvailable: true });
        DownloadCommand = new AsyncRelayCommand(DownloadAsync, () => !IsBusy && SelectedTool is { IsAvailable: false });
        OpenFolderCommand = new RelayCommand(() => _service.OpenToolsFolder());

        _ = RefreshAsync();
    }

    public ObservableCollection<SysinternalsToolStatus> Tools { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand LaunchCommand { get; }
    public AsyncRelayCommand DownloadCommand { get; }
    public RelayCommand OpenFolderCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
                DownloadCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string ToolsDirectory => _service.ToolsDirectory;
    public bool OfflineMode => _settingsService.Settings.OfflineMode;

    public SysinternalsToolStatus? SelectedTool
    {
        get => _selectedTool;
        set
        {
            if (SetProperty(ref _selectedTool, value))
            {
                LaunchCommand.RaiseCanExecuteChanged();
                DownloadCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private async Task RefreshAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Scanning for local Sysinternals tools...";
            var statuses = await _service.GetToolStatusesAsync();
            Tools.Clear();
            foreach (var s in statuses) Tools.Add(s);
            var available = Tools.Count(t => t.IsAvailable);
            StatusMessage = $"{available} of {Tools.Count} tools available locally. Select a tool to launch or download.";
        }
        catch (Exception ex) { StatusMessage = $"Failed: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private void Launch()
    {
        if (SelectedTool is null) return;
        StatusMessage = _service.Launch(SelectedTool)
            ? $"Launched {SelectedTool.Tool.Name}."
            : $"Could not launch {SelectedTool.Tool.Name}.";
    }

    private async Task DownloadAsync()
    {
        if (SelectedTool is null) return;

        if (OfflineMode)
        {
            StatusMessage = "Offline Mode is on. Disable it in Settings to download tools, or copy them into the Sysinternals folder manually.";
            return;
        }

        try
        {
            IsBusy = true;
            var progress = new Progress<string>(msg => StatusMessage = msg);
            var ok = await _service.DownloadToolAsync(SelectedTool, progress);
            if (ok)
            {
                LaunchCommand.RaiseCanExecuteChanged();
                DownloadCommand.RaiseCanExecuteChanged();
            }
        }
        catch (Exception ex) { StatusMessage = $"Download failed: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    public string Id => "Sysinternals";
    public string Title => "Sysinternals";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "Sysinternals module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
