using SysAdminX.Core;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.ProcessMonitor.ViewModels;

public sealed class ProcessMonitorViewModel : ObservableObject, IModuleMetadata
{
    private readonly ProcessMonitorService _service;
    private readonly RollingFileLogger _logger;
    private readonly DispatcherTimer _timer;

    private bool _isBusy;
    private string _statusMessage = "Live process list refreshes every 3 seconds while this view is open.";
    private ProcessInfo? _selectedProcess;
    private bool _isRefreshing;

    public ProcessMonitorViewModel(ProcessMonitorService service, RollingFileLogger logger)
    {
        _service = service;
        _logger = logger;
        Processes = [];
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy);
        EndProcessCommand = new RelayCommand(EndProcess, () => SelectedProcess is not null);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _timer.Tick += async (_, _) => await RefreshAsync();
    }

    public ObservableCollection<ProcessInfo> Processes { get; }
    public AsyncRelayCommand RefreshCommand { get; }
    public RelayCommand EndProcessCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set { if (SetProperty(ref _isBusy, value)) RefreshCommand.RaiseCanExecuteChanged(); }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    public ProcessInfo? SelectedProcess
    {
        get => _selectedProcess;
        set { if (SetProperty(ref _selectedProcess, value)) EndProcessCommand.RaiseCanExecuteChanged(); }
    }

    public void Start() { if (!_timer.IsEnabled) _timer.Start(); _ = RefreshAsync(); }
    public void Stop() { if (_timer.IsEnabled) _timer.Stop(); }

    private async Task RefreshAsync()
    {
        if (_isRefreshing) return;
        try
        {
            _isRefreshing = true;
            IsBusy = true;
            var selectedId = SelectedProcess?.Id;
            var processes = await _service.GetProcessesAsync();
            Processes.Clear();
            foreach (var p in processes) Processes.Add(p);
            if (selectedId is not null)
                SelectedProcess = Processes.FirstOrDefault(p => p.Id == selectedId);
            StatusMessage = $"{Processes.Count} processes. Sorted by memory. Refreshes every 3s.";
        }
        catch (Exception ex) { StatusMessage = $"Failed: {ex.Message}"; }
        finally { IsBusy = false; _isRefreshing = false; }
    }

    private void EndProcess()
    {
        if (SelectedProcess is null) return;
        var name = SelectedProcess.Name;
        var pid = SelectedProcess.Id;
        var confirm = MessageBox.Show(
            $"End process '{name}' (PID {pid})?\n\nUnsaved work in this process will be lost.",
            "Confirm End Task", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        StatusMessage = _service.EndProcess(pid, confirmed: true)
            ? $"Ended '{name}' (PID {pid})."
            : $"Could not end '{name}'. It may be protected or require administrator rights.";
        _ = RefreshAsync();
    }

    public string Id => "ProcessMonitor";
    public string Title => "ProcessMonitor";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "ProcessMonitor module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
