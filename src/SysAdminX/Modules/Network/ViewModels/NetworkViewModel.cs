using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.Network.ViewModels;

public sealed class NetworkViewModel : ObservableObject, IModuleMetadata
{
    private readonly NetworkService _networkService;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private string _statusMessage = "Ready. Load adapters or run a network tool.";
    private string _pingHost = "8.8.8.8";
    private string _dnsHost = "www.microsoft.com";
    private string _traceHost = "8.8.8.8";
    private string _scanHost = "127.0.0.1";
    private string _scanPorts = "22,80,443,445,3389,8080";
    private string _pingResult = "--";
    private string _dnsResult = "--";

    public NetworkViewModel(NetworkService networkService, RollingFileLogger logger)
    {
        _networkService = networkService;
        _logger = logger;
        Adapters = [];
        TracerouteHops = [];
        PortResults = [];

        RefreshAdaptersCommand = new AsyncRelayCommand(RefreshAdaptersAsync, () => !IsBusy);
        PingCommand = new AsyncRelayCommand(RunPingAsync, () => !IsBusy);
        DnsCommand = new AsyncRelayCommand(RunDnsAsync, () => !IsBusy);
        TracerouteCommand = new AsyncRelayCommand(RunTracerouteAsync, () => !IsBusy);
        PortScanCommand = new AsyncRelayCommand(RunPortScanAsync, () => !IsBusy);

        _ = RefreshAdaptersAsync();
    }

    public ObservableCollection<NetworkAdapterInfo> Adapters { get; }
    public ObservableCollection<TracerouteHop> TracerouteHops { get; }
    public ObservableCollection<PortScanResult> PortResults { get; }

    public AsyncRelayCommand RefreshAdaptersCommand { get; }
    public AsyncRelayCommand PingCommand { get; }
    public AsyncRelayCommand DnsCommand { get; }
    public AsyncRelayCommand TracerouteCommand { get; }
    public AsyncRelayCommand PortScanCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshAdaptersCommand.RaiseCanExecuteChanged();
                PingCommand.RaiseCanExecuteChanged();
                DnsCommand.RaiseCanExecuteChanged();
                TracerouteCommand.RaiseCanExecuteChanged();
                PortScanCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string PingHost { get => _pingHost; set => SetProperty(ref _pingHost, value); }
    public string DnsHost { get => _dnsHost; set => SetProperty(ref _dnsHost, value); }
    public string TraceHost { get => _traceHost; set => SetProperty(ref _traceHost, value); }
    public string ScanHost { get => _scanHost; set => SetProperty(ref _scanHost, value); }
    public string ScanPorts { get => _scanPorts; set => SetProperty(ref _scanPorts, value); }
    public string PingResult { get => _pingResult; private set => SetProperty(ref _pingResult, value); }
    public string DnsResult { get => _dnsResult; private set => SetProperty(ref _dnsResult, value); }

    private async Task RefreshAdaptersAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Loading network adapters...";
            var adapters = await _networkService.GetAdaptersAsync();
            Adapters.Clear();
            foreach (var a in adapters) Adapters.Add(a);
            StatusMessage = $"Loaded {Adapters.Count} adapter(s).";
        }
        catch (Exception ex) { StatusMessage = $"Failed: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private async Task RunPingAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = $"Pinging {PingHost}...";
            var r = await _networkService.PingAsync(PingHost);
            PingResult = r.Detail;
            StatusMessage = r.Success ? "Ping complete." : "Ping failed.";
        }
        catch (Exception ex) { PingResult = ex.Message; }
        finally { IsBusy = false; }
    }

    private async Task RunDnsAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = $"Resolving {DnsHost}...";
            var r = await _networkService.LookupAsync(DnsHost);
            DnsResult = r.Detail;
            StatusMessage = r.Success ? "DNS lookup complete." : "DNS lookup failed.";
        }
        catch (Exception ex) { DnsResult = ex.Message; }
        finally { IsBusy = false; }
    }

    private async Task RunTracerouteAsync()
    {
        try
        {
            IsBusy = true;
            TracerouteHops.Clear();
            StatusMessage = $"Tracing route to {TraceHost}...";
            var progress = new Progress<TracerouteHop>(hop => TracerouteHops.Add(hop));
            await _networkService.TracerouteAsync(TraceHost, 30, progress);
            StatusMessage = $"Traceroute complete. {TracerouteHops.Count} hop(s).";
        }
        catch (Exception ex) { StatusMessage = $"Traceroute failed: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private async Task RunPortScanAsync()
    {
        try
        {
            IsBusy = true;
            PortResults.Clear();
            var ports = ParsePorts(ScanPorts);
            StatusMessage = $"Scanning {ports.Count} port(s) on {ScanHost}...";
            var progress = new Progress<PortScanResult>(r => { if (r.IsOpen) PortResults.Add(r); });
            var all = await _networkService.ScanPortsAsync(ScanHost, ports, 1500, progress);
            // Ensure sorted final view of open ports
            PortResults.Clear();
            foreach (var r in all.Where(r => r.IsOpen)) PortResults.Add(r);
            StatusMessage = $"Scan complete. {PortResults.Count} open of {ports.Count} scanned.";
        }
        catch (Exception ex) { StatusMessage = $"Scan failed: {ex.Message}"; }
        finally { IsBusy = false; }
    }

    private static List<int> ParsePorts(string input)
    {
        var ports = new HashSet<int>();
        foreach (var token in input.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries))
        {
            if (token.Contains('-'))
            {
                var range = token.Split('-', 2);
                if (int.TryParse(range[0], out var start) && int.TryParse(range[1], out var end))
                    for (var p = start; p <= end && p <= 65535; p++) ports.Add(p);
            }
            else if (int.TryParse(token, out var port) && port is > 0 and <= 65535)
            {
                ports.Add(port);
            }
        }
        return ports.OrderBy(p => p).ToList();
    }

    public string Id => "Network";
    public string Title => "Network";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "Network module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
