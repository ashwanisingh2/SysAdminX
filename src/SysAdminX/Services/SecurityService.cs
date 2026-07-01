using System.Management;
using System.Net.NetworkInformation;

namespace SysAdminX.Services;

public sealed class SecurityService
{
    private readonly RollingFileLogger _logger;

    public SecurityService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public Task<SecurityBaseline> RunBaselineAsync(CancellationToken ct = default)
        => Task.Run(() => RunBaseline(ct), ct);

    private SecurityBaseline RunBaseline(CancellationToken ct)
    {
        _logger.Info("Security baseline scan started.");
        var baseline = new SecurityBaseline();

        baseline.FirewallProfiles = SafeGet("Firewall profiles", GetFirewallProfiles, []);
        ct.ThrowIfCancellationRequested();

        baseline.LocalAdmins = SafeGet("Local administrators", GetLocalAdmins, []);
        ct.ThrowIfCancellationRequested();

        baseline.SharedFolders = SafeGet("Shared folders", GetSharedFolders, []);
        ct.ThrowIfCancellationRequested();

        baseline.Services = SafeGet("Auto-start services", GetAutoStartServices, []);
        ct.ThrowIfCancellationRequested();

        baseline.BitLockerStatus = SafeGet("BitLocker status", GetBitLockerStatus, "Unknown (requires admin or WMI provider)");
        ct.ThrowIfCancellationRequested();

        baseline.UacEnabled = SafeGet("UAC status", GetUacStatus, null);
        baseline.RdpEnabled = SafeGet("RDP status", GetRdpStatus, null);
        baseline.GuestAccountEnabled = SafeGet("Guest account", GetGuestAccountStatus, null);

        _logger.Info("Security baseline scan complete.");
        return baseline;
    }

    // ── Firewall ─────────────────────────────────────────────────────────────

    private static List<FirewallProfileInfo> GetFirewallProfiles()
    {
        var results = new List<FirewallProfileInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "root\\StandardCimv2",
                "SELECT Name, Enabled FROM MSFT_NetFirewallProfile");
            foreach (ManagementObject obj in searcher.Get().Cast<ManagementObject>())
            {
                results.Add(new FirewallProfileInfo
                {
                    Name = Convert.ToString(obj["Name"]) ?? "Unknown",
                    IsEnabled = Convert.ToBoolean(obj["Enabled"])
                });
            }
        }
        catch
        {
            // Fallback: try legacy WMI namespace
            try
            {
                using var searcher = new ManagementObjectSearcher(
                    "root\\CIMV2",
                    "SELECT Name FROM Win32_Service WHERE Name='MpsSvc'");
                foreach (ManagementObject obj in searcher.Get().Cast<ManagementObject>())
                {
                    results.Add(new FirewallProfileInfo { Name = "Windows Firewall Service", IsEnabled = true });
                }
            }
            catch { /* best effort */ }
        }
        return results;
    }

    // ── Local admins ─────────────────────────────────────────────────────────

    private static List<string> GetLocalAdmins()
    {
        var admins = new List<string>();
        using var searcher = new ManagementObjectSearcher(
            "root\\CIMV2",
            "SELECT * FROM Win32_GroupUser WHERE GroupComponent=\"Win32_Group.Domain='" +
            Environment.MachineName + "',Name='Administrators'\"");
        foreach (ManagementObject obj in searcher.Get().Cast<ManagementObject>())
        {
            var part = Convert.ToString(obj["PartComponent"]) ?? string.Empty;
            // Extract Name= from the path
            var nameStart = part.IndexOf("Name=\"", StringComparison.OrdinalIgnoreCase);
            if (nameStart >= 0)
            {
                nameStart += 6;
                var nameEnd = part.IndexOf('"', nameStart);
                if (nameEnd > nameStart)
                    admins.Add(part[nameStart..nameEnd]);
            }
        }
        return admins;
    }

    // ── Shared folders ───────────────────────────────────────────────────────

    private static List<SharedFolderInfo> GetSharedFolders()
    {
        using var searcher = new ManagementObjectSearcher(
            "root\\CIMV2",
            "SELECT Name, Path, Description, Type FROM Win32_Share");
        return searcher.Get()
            .Cast<ManagementObject>()
            .Select(obj => new SharedFolderInfo
            {
                Name = Convert.ToString(obj["Name"]) ?? string.Empty,
                Path = Convert.ToString(obj["Path"]) ?? string.Empty,
                Description = Convert.ToString(obj["Description"]) ?? string.Empty,
                IsAdmin = (Convert.ToUInt32(obj["Type"] ?? 0) & 0x80000000) != 0
            })
            .ToList();
    }

    // ── Auto-start services ──────────────────────────────────────────────────

    private static List<ServiceInfo> GetAutoStartServices()
    {
        using var searcher = new ManagementObjectSearcher(
            "root\\CIMV2",
            "SELECT Name, DisplayName, State, StartMode, PathName FROM Win32_Service WHERE StartMode='Auto'");
        return searcher.Get()
            .Cast<ManagementObject>()
            .Select(obj => new ServiceInfo
            {
                Name = Convert.ToString(obj["Name"]) ?? string.Empty,
                DisplayName = Convert.ToString(obj["DisplayName"]) ?? string.Empty,
                State = Convert.ToString(obj["State"]) ?? string.Empty,
                StartMode = Convert.ToString(obj["StartMode"]) ?? string.Empty,
                PathName = Convert.ToString(obj["PathName"]) ?? string.Empty
            })
            .OrderBy(s => s.DisplayName)
            .ToList();
    }

    // ── BitLocker ────────────────────────────────────────────────────────────

    private static string GetBitLockerStatus()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "root\\CIMV2\\Security\\MicrosoftVolumeEncryption",
                "SELECT DriveLetter, ProtectionStatus FROM Win32_EncryptableVolume");
            var parts = new List<string>();
            foreach (ManagementObject obj in searcher.Get().Cast<ManagementObject>())
            {
                var drive = Convert.ToString(obj["DriveLetter"]) ?? "?";
                var status = Convert.ToUInt32(obj["ProtectionStatus"] ?? 0) switch
                {
                    0 => "Unprotected",
                    1 => "Protected",
                    2 => "Unknown",
                    _ => "Unknown"
                };
                parts.Add($"{drive}: {status}");
            }
            return parts.Count > 0 ? string.Join(", ", parts) : "No encryptable volumes found";
        }
        catch
        {
            return "Unavailable (requires admin or BitLocker WMI provider)";
        }
    }

    // ── UAC ──────────────────────────────────────────────────────────────────

    private static bool? GetUacStatus()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System");
            var val = key?.GetValue("EnableLUA");
            return val is not null && Convert.ToInt32(val) == 1;
        }
        catch { return null; }
    }

    // ── RDP ──────────────────────────────────────────────────────────────────

    private static bool? GetRdpStatus()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\Terminal Server");
            var val = key?.GetValue("fDenyTSConnections");
            return val is not null && Convert.ToInt32(val) == 0;
        }
        catch { return null; }
    }

    // ── Guest account ────────────────────────────────────────────────────────

    private static bool? GetGuestAccountStatus()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "root\\CIMV2",
                "SELECT Name, Disabled FROM Win32_UserAccount WHERE Name='Guest' AND LocalAccount=TRUE");
            foreach (ManagementObject obj in searcher.Get().Cast<ManagementObject>())
            {
                var disabled = Convert.ToBoolean(obj["Disabled"] ?? true);
                return !disabled; // enabled = true means guest is ON
            }
            return null;
        }
        catch { return null; }
    }

    // ── Helper ───────────────────────────────────────────────────────────────

    private T SafeGet<T>(string operation, Func<T> getter, T fallback)
    {
        try
        {
            return getter();
        }
        catch (Exception ex)
        {
            _logger.Warn($"Security baseline '{operation}' failed: {ex.Message}");
            return fallback;
        }
    }
}

// ── Models ───────────────────────────────────────────────────────────────────

public sealed class SecurityBaseline
{
    public List<FirewallProfileInfo> FirewallProfiles { get; set; } = [];
    public List<string> LocalAdmins { get; set; } = [];
    public List<SharedFolderInfo> SharedFolders { get; set; } = [];
    public List<ServiceInfo> Services { get; set; } = [];
    public string BitLockerStatus { get; set; } = string.Empty;
    public bool? UacEnabled { get; set; }
    public bool? RdpEnabled { get; set; }
    public bool? GuestAccountEnabled { get; set; }

    public string UacDisplay => UacEnabled switch { true => "Enabled ✓", false => "Disabled ⚠", null => "Unknown" };
    public string RdpDisplay => RdpEnabled switch { true => "Enabled", false => "Disabled", null => "Unknown" };
    public string GuestDisplay => GuestAccountEnabled switch { true => "Enabled ⚠", false => "Disabled ✓", null => "Unknown" };
}

public sealed class FirewallProfileInfo
{
    public string Name { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public string StatusText => IsEnabled ? "Enabled ✓" : "Disabled ⚠";
}

public sealed class SharedFolderInfo
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public string TypeText => IsAdmin ? "Admin$" : "Shared";
}

public sealed class ServiceInfo
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string StartMode { get; set; } = string.Empty;
    public string PathName { get; set; } = string.Empty;
}
