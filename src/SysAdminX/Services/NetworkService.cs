using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using SysAdminX.Models;

namespace SysAdminX.Services;

public sealed class NetworkService
{
    private static readonly TimeSpan PingTimeout = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan DnsTimeout = TimeSpan.FromSeconds(6);

    private readonly RollingFileLogger _logger;

    public NetworkService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    // ── Adapter list ────────────────────────────────────────────────────────────

    public Task<List<NetworkAdapterInfo>> GetAdaptersAsync(CancellationToken ct = default)
        => Task.Run(() => GetAdapters(), ct);

    private static List<NetworkAdapterInfo> GetAdapters()
    {
        return NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .Select(n =>
            {
                var ip4 = n.GetIPProperties()
                    .UnicastAddresses
                    .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                    .Select(a => a.Address.ToString())
                    .FirstOrDefault() ?? "--";

                var gw = n.GetIPProperties()
                    .GatewayAddresses
                    .Where(g => g.Address.AddressFamily == AddressFamily.InterNetwork)
                    .Select(g => g.Address.ToString())
                    .FirstOrDefault() ?? "--";

                var dns = string.Join(", ", n.GetIPProperties()
                    .DnsAddresses
                    .Where(d => d.AddressFamily == AddressFamily.InterNetwork)
                    .Select(d => d.ToString()));

                return new NetworkAdapterInfo
                {
                    Name = n.Name,
                    Description = n.Description,
                    Status = n.OperationalStatus.ToString(),
                    IsUp = n.OperationalStatus == OperationalStatus.Up,
                    Ipv4 = ip4,
                    Gateway = gw,
                    DnsServers = string.IsNullOrWhiteSpace(dns) ? "--" : dns,
                    SpeedMbps = n.Speed > 0 ? n.Speed / 1_000_000 : 0
                };
            })
            .OrderByDescending(a => a.IsUp)
            .ThenBy(a => a.Name)
            .ToList();
    }

    // ── Ping ────────────────────────────────────────────────────────────────────

    public async Task<PingResult> PingAsync(string host, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(host))
            return new PingResult { Host = host, Success = false, Detail = "Host cannot be empty." };

        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, (int)PingTimeout.TotalMilliseconds).ConfigureAwait(false);
            var success = reply.Status == IPStatus.Success;
            _logger.Info($"Ping {host}: {reply.Status} ({reply.RoundtripTime} ms)");
            return new PingResult
            {
                Host = host,
                Success = success,
                RoundtripMs = success ? reply.RoundtripTime : -1,
                Detail = success ? $"Reply in {reply.RoundtripTime} ms." : $"Failed: {reply.Status}."
            };
        }
        catch (Exception ex)
        {
            _logger.Error($"Ping {host} failed.", ex);
            return new PingResult { Host = host, Success = false, Detail = ex.Message };
        }
    }

    // ── DNS lookup ──────────────────────────────────────────────────────────────

    public async Task<DnsLookupResult> LookupAsync(string host, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(host))
            return new DnsLookupResult { Host = host, Success = false, Detail = "Host cannot be empty." };

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(DnsTimeout);
            var addresses = await Dns.GetHostAddressesAsync(host, cts.Token).ConfigureAwait(false);
            var ipList = string.Join(", ", addresses.Select(a => a.ToString()));
            _logger.Info($"DNS lookup {host}: {ipList}");
            return new DnsLookupResult
            {
                Host = host,
                Success = addresses.Length > 0,
                Addresses = addresses.Select(a => a.ToString()).ToList(),
                Detail = addresses.Length > 0 ? ipList : "No address records returned."
            };
        }
        catch (Exception ex)
        {
            _logger.Error($"DNS lookup {host} failed.", ex);
            return new DnsLookupResult { Host = host, Success = false, Detail = ex.Message };
        }
    }

    // ── Traceroute ──────────────────────────────────────────────────────────────

    public async Task<List<TracerouteHop>> TracerouteAsync(
        string host,
        int maxHops = 30,
        IProgress<TracerouteHop>? progress = null,
        CancellationToken ct = default)
    {
        var hops = new List<TracerouteHop>();
        if (string.IsNullOrWhiteSpace(host))
            return hops;

        _logger.Info($"Traceroute to {host} started.");
        for (var ttl = 1; ttl <= maxHops; ttl++)
        {
            ct.ThrowIfCancellationRequested();
            var hop = await ProbeHopAsync(host, ttl, ct).ConfigureAwait(false);
            hops.Add(hop);
            progress?.Report(hop);
            if (hop.Status == IPStatus.Success)
                break;
        }

        _logger.Info($"Traceroute to {host} done. {hops.Count} hop(s).");
        return hops;
    }

    private static async Task<TracerouteHop> ProbeHopAsync(string host, int ttl, CancellationToken ct)
    {
        try
        {
            using var ping = new Ping();
            var options = new PingOptions(ttl, dontFragment: true);
            var reply = await ping.SendPingAsync(host, 3000, new byte[32], options).ConfigureAwait(false);
            return new TracerouteHop
            {
                Ttl = ttl,
                Address = reply.Address?.ToString() ?? "*",
                RoundtripMs = reply.RoundtripTime,
                Status = reply.Status
            };
        }
        catch
        {
            return new TracerouteHop { Ttl = ttl, Address = "*", RoundtripMs = -1, Status = IPStatus.Unknown };
        }
    }

    // ── Port scan ───────────────────────────────────────────────────────────────

    public async Task<List<PortScanResult>> ScanPortsAsync(
        string host,
        IEnumerable<int> ports,
        int timeoutMs = 1500,
        IProgress<PortScanResult>? progress = null,
        CancellationToken ct = default)
    {
        var results = new List<PortScanResult>();
        var portList = ports.ToList();
        _logger.Info($"Port scan {host} ({portList.Count} ports) started.");

        var semaphore = new SemaphoreSlim(32); // max 32 concurrent probes
        var tasks = portList.Select(async port =>
        {
            await semaphore.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                ct.ThrowIfCancellationRequested();
                var result = await ProbePortAsync(host, port, timeoutMs).ConfigureAwait(false);
                lock (results) results.Add(result);
                progress?.Report(result);
                return result;
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(tasks).ConfigureAwait(false);
        _logger.Info($"Port scan {host} done.");
        return results.OrderBy(r => r.Port).ToList();
    }

    private static async Task<PortScanResult> ProbePortAsync(string host, int port, int timeoutMs)
    {
        using var tcp = new TcpClient();
        try
        {
            using var cts = new CancellationTokenSource(timeoutMs);
            await tcp.ConnectAsync(host, port, cts.Token).ConfigureAwait(false);
            return new PortScanResult { Port = port, IsOpen = true };
        }
        catch
        {
            return new PortScanResult { Port = port, IsOpen = false };
        }
    }
}

// ── Result models ────────────────────────────────────────────────────────────────

public sealed class NetworkAdapterInfo
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsUp { get; set; }
    public string Ipv4 { get; set; } = string.Empty;
    public string Gateway { get; set; } = string.Empty;
    public string DnsServers { get; set; } = string.Empty;
    public long SpeedMbps { get; set; }
    public string StatusDisplay => IsUp ? "Up" : "Down";
}

public sealed class PingResult
{
    public string Host { get; set; } = string.Empty;
    public bool Success { get; set; }
    public long RoundtripMs { get; set; }
    public string Detail { get; set; } = string.Empty;
}

public sealed class DnsLookupResult
{
    public string Host { get; set; } = string.Empty;
    public bool Success { get; set; }
    public List<string> Addresses { get; set; } = [];
    public string Detail { get; set; } = string.Empty;
}

public sealed class TracerouteHop
{
    public int Ttl { get; set; }
    public string Address { get; set; } = string.Empty;
    public long RoundtripMs { get; set; }
    public IPStatus Status { get; set; }
    public string DisplayMs => RoundtripMs >= 0 ? $"{RoundtripMs} ms" : "* ms";
    public string StatusDisplay => Status == IPStatus.Success ? "Dest" : Status == IPStatus.TtlExpired ? "Transit" : "*";
}

public sealed class PortScanResult
{
    public int Port { get; set; }
    public bool IsOpen { get; set; }
    public string StatusText => IsOpen ? "Open" : "Closed";
    public string ServiceHint => WellKnownPorts.TryGetValue(Port, out var svc) ? svc : "--";

    private static readonly Dictionary<int, string> WellKnownPorts = new()
    {
        [21] = "FTP", [22] = "SSH", [23] = "Telnet", [25] = "SMTP",
        [53] = "DNS", [80] = "HTTP", [110] = "POP3", [135] = "RPC",
        [139] = "NetBIOS", [143] = "IMAP", [389] = "LDAP", [443] = "HTTPS",
        [445] = "SMB", [636] = "LDAPS", [1433] = "MSSQL", [3306] = "MySQL",
        [3389] = "RDP", [5985] = "WinRM-HTTP", [5986] = "WinRM-HTTPS",
        [8080] = "HTTP-Alt", [8443] = "HTTPS-Alt"
    };
}
