using System.Management;

namespace SysAdminX.Services;

/// <summary>
/// Read-only hardware/asset inventory via WMI: CPU, GPU, RAM modules,
/// motherboard, BIOS, and physical disks. Useful for asset management.
/// </summary>
public sealed class HardwareInventoryService
{
    private readonly RollingFileLogger _logger;

    public HardwareInventoryService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public Task<List<HardwareItem>> GetInventoryAsync(CancellationToken ct = default)
        => Task.Run(() => GetInventory(ct), ct);

    private List<HardwareItem> GetInventory(CancellationToken ct)
    {
        var items = new List<HardwareItem>();

        Add(items, "CPU", "Win32_Processor",
            o => Str(o, "Name"),
            o => $"{Str(o, "NumberOfCores")} cores / {Str(o, "NumberOfLogicalProcessors")} threads, {Str(o, "MaxClockSpeed")} MHz");

        Add(items, "GPU", "Win32_VideoController",
            o => Str(o, "Name"),
            o => $"Driver {Str(o, "DriverVersion")}, {Bytes(o, "AdapterRAM")} VRAM");

        AddMemory(items);

        Add(items, "Motherboard", "Win32_BaseBoard",
            o => $"{Str(o, "Manufacturer")} {Str(o, "Product")}",
            o => $"Serial: {Str(o, "SerialNumber")}");

        Add(items, "BIOS", "Win32_BIOS",
            o => $"{Str(o, "Manufacturer")} {Str(o, "SMBIOSBIOSVersion")}",
            o => $"Release: {Str(o, "ReleaseDate")}, Serial: {Str(o, "SerialNumber")}");

        Add(items, "Disk", "Win32_DiskDrive",
            o => Str(o, "Model"),
            o => $"{Bytes(o, "Size")}, {Str(o, "InterfaceType")}, {Str(o, "MediaType")}");

        Add(items, "System", "Win32_ComputerSystem",
            o => $"{Str(o, "Manufacturer")} {Str(o, "Model")}",
            o => $"{Str(o, "SystemType")}, {Bytes(o, "TotalPhysicalMemory")} RAM, User: {Str(o, "UserName")}");

        _logger.Info($"HardwareInventory: collected {items.Count} item(s).");
        return items;
    }

    private void Add(List<HardwareItem> items, string category, string wmiClass, Func<ManagementObject, string> name, Func<ManagementObject, string> detail)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher($"SELECT * FROM {wmiClass}");
            foreach (ManagementObject o in searcher.Get().Cast<ManagementObject>())
                items.Add(new HardwareItem { Category = category, Name = name(o).Trim(), Detail = detail(o).Trim() });
        }
        catch (Exception ex)
        {
            _logger.Warn($"HardwareInventory: {wmiClass} query failed: {ex.Message}");
        }
    }

    private void AddMemory(List<HardwareItem> items)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory");
            var slot = 1;
            foreach (ManagementObject o in searcher.Get().Cast<ManagementObject>())
            {
                items.Add(new HardwareItem
                {
                    Category = "RAM Module",
                    Name = $"Slot {slot++}: {Bytes(o, "Capacity")}",
                    Detail = $"{Str(o, "Manufacturer")} {Str(o, "PartNumber")}, {Str(o, "Speed")} MHz"
                });
            }
        }
        catch (Exception ex)
        {
            _logger.Warn($"HardwareInventory: memory query failed: {ex.Message}");
        }
    }

    private static string Str(ManagementObject o, string prop)
    {
        try { return o[prop]?.ToString()?.Trim() ?? "--"; } catch { return "--"; }
    }

    private static string Bytes(ManagementObject o, string prop)
    {
        try
        {
            var raw = o[prop];
            if (raw is null) return "--";
            var bytes = Convert.ToDouble(raw);
            string[] u = ["B", "KB", "MB", "GB", "TB"]; var i = 0;
            while (bytes >= 1024 && i < u.Length - 1) { bytes /= 1024; i++; }
            return $"{bytes:0.#} {u[i]}";
        }
        catch { return "--"; }
    }
}

public sealed class HardwareItem
{
    public string Category { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
}
