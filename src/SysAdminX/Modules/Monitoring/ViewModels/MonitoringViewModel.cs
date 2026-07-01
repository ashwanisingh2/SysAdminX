using SysAdminX.Core;
using System.Collections.ObjectModel;
using System.Windows.Threading;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.Monitoring.ViewModels;

public sealed class MonitoringViewModel : ObservableObject, IModuleMetadata
{
    private const int HistoryWindow = 60; // keep last 60 samples

    private readonly MonitoringService _service;
    private readonly RollingFileLogger _logger;
    private readonly DispatcherTimer _timer;

    private double _cpuPercent;
    private double _memoryPercent;
    private double _diskPercent;
    private string _memoryDetail = "--";
    private string _statusMessage = "Live metrics sample every 2 seconds while this view is open.";
    private bool _isMonitoring;

    public MonitoringViewModel(MonitoringService service, RollingFileLogger logger)
    {
        _service = service;
        _logger = logger;
        CpuHistory = [];
        MemoryHistory = [];
        DiskHistory = [];

        ToggleCommand = new RelayCommand(Toggle);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += async (_, _) => await SampleAsync();
    }

    public ObservableCollection<MetricSample> CpuHistory { get; }
    public ObservableCollection<MetricSample> MemoryHistory { get; }
    public ObservableCollection<MetricSample> DiskHistory { get; }
    public RelayCommand ToggleCommand { get; }

    public double CpuPercent { get => _cpuPercent; private set { if (SetProperty(ref _cpuPercent, value)) OnPropertyChanged(nameof(CpuText)); } }
    public double MemoryPercent { get => _memoryPercent; private set { if (SetProperty(ref _memoryPercent, value)) OnPropertyChanged(nameof(MemoryText)); } }
    public double DiskPercent { get => _diskPercent; private set { if (SetProperty(ref _diskPercent, value)) OnPropertyChanged(nameof(DiskText)); } }

    public string CpuText => $"{CpuPercent:0}%";
    public string MemoryText => $"{MemoryPercent:0}%";
    public string DiskText => $"{DiskPercent:0}%";

    public string MemoryDetail { get => _memoryDetail; private set => SetProperty(ref _memoryDetail, value); }
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    public bool IsMonitoring
    {
        get => _isMonitoring;
        private set { if (SetProperty(ref _isMonitoring, value)) OnPropertyChanged(nameof(ToggleText)); }
    }

    public string ToggleText => IsMonitoring ? "Pause" : "Start";

    public void Start()
    {
        if (_timer.IsEnabled) return;
        _timer.Start();
        IsMonitoring = true;
        _ = SampleAsync();
        _logger.Info("Monitoring started.");
    }

    public void Stop()
    {
        if (!_timer.IsEnabled) return;
        _timer.Stop();
        IsMonitoring = false;
        _logger.Info("Monitoring stopped.");
    }

    private void Toggle()
    {
        if (IsMonitoring) Stop();
        else Start();
    }

    private async Task SampleAsync()
    {
        try
        {
            var s = await _service.SampleAsync();
            CpuPercent = s.CpuPercent;
            MemoryPercent = s.MemoryPercent;
            DiskPercent = s.DiskPercent;
            MemoryDetail = s.MemoryTotalMb > 0 ? $"{s.MemoryUsedMb} MB / {s.MemoryTotalMb} MB" : "--";

            Push(CpuHistory, s);
            Push(MemoryHistory, s);
            Push(DiskHistory, s);

            StatusMessage = $"Last sample {s.TimeLabel}. CPU {s.CpuPercent:0}% · RAM {s.MemoryPercent:0}% · Disk {s.DiskPercent:0}%";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Sampling failed: {ex.Message}";
        }
    }

    private static void Push(ObservableCollection<MetricSample> history, MetricSample sample)
    {
        history.Add(sample);
        while (history.Count > HistoryWindow)
            history.RemoveAt(0);
    }

    public string Id => "Monitoring";
    public string Title => "Monitoring";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "Monitoring module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
