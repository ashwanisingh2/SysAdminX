using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.LanScanner.ViewModels
{
    public class LanHost
    {
        public string IpAddress { get; set; } = "";
        public string HostName { get; set; } = "";
        public string RoundTrip { get; set; } = "";
    }

    public class LanScannerViewModel : ObservableObject, IModuleMetadata
    {
        private string _status = "Scan discovers active devices on your local /24 subnet.";
        private string _subnet = "";
        private bool _isBusy;

        public LanScannerViewModel()
        {
            Hosts = new ObservableCollection<LanHost>();
            _subnet = DetectSubnetPrefix();
            ScanCommand = new RelayCommand(async () => await ScanAsync(), () => !IsBusy);
            _ = Task.CompletedTask;
        }

        public string Id => "lanscan";
        public string Title => "LAN Scanner";
        public string IconGlyph => "\uE968";
        public string Category => "Network";
        public string Description => "Discover active devices on the local network.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 62;
        public RiskLevel Risk => RiskLevel.Low;

        public ObservableCollection<LanHost> Hosts { get; }
        public ICommand ScanCommand { get; }
        public string Status { get => _status; set => SetProperty(ref _status, value); }
        public string Subnet { get => _subnet; set => SetProperty(ref _subnet, value); }
        public bool IsBusy
        {
            get => _isBusy;
            set { if (SetProperty(ref _isBusy, value)) ((RelayCommand)ScanCommand).RaiseCanExecuteChanged(); }
        }

        private async Task ScanAsync()
        {
            if (IsBusy) return;
            if (string.IsNullOrWhiteSpace(Subnet))
            {
                Status = "Could not detect subnet. Enter a prefix like 192.168.1.";
                return;
            }
            IsBusy = true;
            Hosts.Clear();
            Status = $"Scanning {Subnet}0/24 ...";
            try
            {
                var prefix = Subnet.EndsWith(".") ? Subnet : Subnet + ".";
                var tasks = Enumerable.Range(1, 254).Select(async i =>
                {
                    var ip = $"{prefix}{i}";
                    try
                    {
                        using var ping = new Ping();
                        var reply = await ping.SendPingAsync(ip, 600);
                        if (reply.Status == IPStatus.Success)
                        {
                            var host = new LanHost { IpAddress = ip, RoundTrip = $"{reply.RoundtripTime} ms" };
                            try { host.HostName = (await Dns.GetHostEntryAsync(ip)).HostName; }
                            catch { host.HostName = "--"; }
                            return host;
                        }
                    }
                    catch { }
                    return null;
                });

                var results = (await Task.WhenAll(tasks))
                    .Where(h => h is not null)
                    .OrderBy(h => int.Parse(h!.IpAddress.Split('.').Last()))
                    .ToList();

                foreach (var h in results) Hosts.Add(h!);
                Status = $"Found {Hosts.Count} active device(s) on {prefix}0/24.";
            }
            catch (Exception ex) { Status = $"Scan failed: {ex.Message}"; }
            finally { IsBusy = false; }
        }

        private static string DetectSubnetPrefix()
        {
            try
            {
                var ip = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                    .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                    .Select(a => a.Address.ToString())
                    .FirstOrDefault(a => !a.StartsWith("169.254"));
                if (ip is null) return "";
                var parts = ip.Split('.');
                return $"{parts[0]}.{parts[1]}.{parts[2]}.";
            }
            catch { return ""; }
        }
    }
}
