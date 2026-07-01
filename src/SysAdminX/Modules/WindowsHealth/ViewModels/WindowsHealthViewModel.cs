using SysAdminX.Core;
using System.Collections.ObjectModel;
using System.Windows.Threading;
using SysAdminX.Core;
using SysAdminX.Models;
using SysAdminX.Services;

namespace SysAdminX.Modules.WindowsHealth.ViewModels;

public sealed class WindowsHealthViewModel : ObservableObject, IModuleMetadata
{
    private readonly WindowsHealthService _healthService;
    private readonly RollingFileLogger _logger;
    private readonly DispatcherTimer _timer;
    private bool _isRefreshing;
    private string _statusMessage = "Waiting for first refresh...";
    private double _cpuUsagePercent;
    private double _memoryUsagePercent;
    private string _memorySummary = "--";
    private string _osDisplay = "--";
    private string _uptimeDisplay = "--";
    private string _pendingUpdatesDisplay = "--";
    private string _lastUpdatedDisplay = "--";

    public WindowsHealthViewModel(WindowsHealthService healthService, RollingFileLogger logger)
    {
        _healthService = healthService;
        _logger = logger;
        Drives = [];
        StartupApps = [];
        Warnings = [];
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsRefreshing);

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3)
        };
        _timer.Tick += async (_, _) => await RefreshAsync();
    }

    public ObservableCollection<DriveHealthInfo> Drives { get; }
    public ObservableCollection<StartupAppInfo> StartupApps { get; }
    public ObservableCollection<string> Warnings { get; }
    public AsyncRelayCommand RefreshCommand { get; }

    public bool IsRefreshing
    {
        get => _isRefreshing;
        private set
        {
            if (SetProperty(ref _isRefreshing, value))
                RefreshCommand.RaiseCanExecuteChanged();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public double CpuUsagePercent
    {
        get => _cpuUsagePercent;
        private set
        {
            if (SetProperty(ref _cpuUsagePercent, value))
                OnPropertyChanged(nameof(CpuUsageText));
        }
    }

    public string CpuUsageText => $"{CpuUsagePercent:0}%";

    public double MemoryUsagePercent
    {
        get => _memoryUsagePercent;
        private set
        {
            if (SetProperty(ref _memoryUsagePercent, value))
                OnPropertyChanged(nameof(MemoryUsageText));
        }
    }

    public string MemoryUsageText => $"{MemoryUsagePercent:0}%";

    public string MemorySummary
    {
        get => _memorySummary;
        private set => SetProperty(ref _memorySummary, value);
    }

    public string OsDisplay
    {
        get => _osDisplay;
        private set => SetProperty(ref _osDisplay, value);
    }

    public string UptimeDisplay
    {
        get => _uptimeDisplay;
        private set => SetProperty(ref _uptimeDisplay, value);
    }

    public string PendingUpdatesDisplay
    {
        get => _pendingUpdatesDisplay;
        private set => SetProperty(ref _pendingUpdatesDisplay, value);
    }

    public string LastUpdatedDisplay
    {
        get => _lastUpdatedDisplay;
        private set => SetProperty(ref _lastUpdatedDisplay, value);
    }


    public void StartLiveRefresh()
    {
        if (!_timer.IsEnabled)
            _timer.Start();

        _ = RefreshAsync();
        _logger.Info("Windows Health live refresh started.");
    }

    public void StopLiveRefresh()
    {
        if (_timer.IsEnabled)
        {
            _timer.Stop();
            _logger.Info("Windows Health live refresh stopped.");
        }
    }

    private async Task RefreshAsync()
    {
        if (IsRefreshing)
            return;

        try
        {
            IsRefreshing = true;
            StatusMessage = "Refreshing health data...";
            var snapshot = await _healthService.GetSnapshotAsync();
            ApplySnapshot(snapshot);
            StatusMessage = "Live values refresh every 3 seconds.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Refresh failed: {ex.Message}";
            _logger.Error("Windows Health refresh failed.", ex);
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private void ApplySnapshot(HealthSnapshot snapshot)
    {
        CpuUsagePercent = Math.Clamp(snapshot.CpuUsagePercent, 0, 100);
        MemoryUsagePercent = Math.Clamp(snapshot.MemoryUsagePercent, 0, 100);
        MemorySummary = $"{DriveHealthInfo.FormatBytes(snapshot.UsedMemoryBytes)} used of {DriveHealthInfo.FormatBytes(snapshot.TotalMemoryBytes)}";
        OsDisplay = string.IsNullOrWhiteSpace(snapshot.OsDisplay) ? "Unavailable" : snapshot.OsDisplay;
        UptimeDisplay = FormatUptime(snapshot.Uptime);
        PendingUpdatesDisplay = snapshot.PendingWindowsUpdates?.ToString() ?? "Unknown";
        LastUpdatedDisplay = snapshot.Timestamp.ToString("HH:mm:ss");

        Drives.Clear();
        foreach (var drive in snapshot.Drives)
            Drives.Add(drive);

        StartupApps.Clear();
        foreach (var app in snapshot.StartupApps)
            StartupApps.Add(app);

        Warnings.Clear();
        foreach (var warning in snapshot.Warnings)
            Warnings.Add(warning);
    }

    private static string FormatUptime(TimeSpan uptime)
        => $"{(int)uptime.TotalDays}d {uptime.Hours}h {uptime.Minutes}m";

    public string Id => "WindowsHealth";
    public string Title => "WindowsHealth";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "WindowsHealth module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
