using System.Diagnostics;

namespace SysAdminX.Services;

/// <summary>
/// Quick-launch catalog of built-in Windows administration utilities. These
/// ship with Windows, so the toolkit stays portable with no extra downloads.
/// </summary>
public sealed class PortableToolsService
{
    private readonly RollingFileLogger _logger;

    public PortableToolsService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public List<PortableTool> GetTools() =>
    [
        new("Task Manager", "Processes, performance, and startup impact.", "taskmgr.exe", "System"),
        new("Registry Editor", "Edit the Windows registry.", "regedit.exe", "System"),
        new("System Configuration", "Boot options and startup services (msconfig).", "msconfig.exe", "System"),
        new("System Information", "Detailed hardware and OS inventory (msinfo32).", "msinfo32.exe", "System"),
        new("Device Manager", "Manage hardware and drivers.", "devmgmt.msc", "Hardware"),
        new("Disk Management", "Partitions, volumes, and drive letters.", "diskmgmt.msc", "Storage"),
        new("Disk Cleanup", "Free up disk space (cleanmgr).", "cleanmgr.exe", "Storage"),
        new("Defragment / Optimize Drives", "Optimize and defragment drives.", "dfrgui.exe", "Storage"),
        new("Services", "Start, stop, and configure services.", "services.msc", "System"),
        new("Event Viewer", "System, application, and security logs.", "eventvwr.msc", "Diagnostics"),
        new("Resource Monitor", "Live CPU, disk, network, and memory detail.", "resmon.exe", "Diagnostics"),
        new("Performance Monitor", "Data collector sets and counters.", "perfmon.exe", "Diagnostics"),
        new("Local Group Policy Editor", "Edit local policies (gpedit).", "gpedit.msc", "Policy"),
        new("Local Users and Groups", "Manage local accounts (lusrmgr).", "lusrmgr.msc", "Accounts"),
        new("Computer Management", "Consolidated management console.", "compmgmt.msc", "System"),
        new("Control Panel", "Classic Control Panel.", "control.exe", "System"),
        new("Command Prompt", "Windows command shell.", "cmd.exe", "Shell"),
        new("Windows PowerShell", "PowerShell console.", "powershell.exe", "Shell"),
        new("DirectX Diagnostics", "Graphics and sound diagnostics (dxdiag).", "dxdiag.exe", "Diagnostics"),
        new("Windows Memory Diagnostic", "Test RAM for errors (mdsched).", "mdsched.exe", "Diagnostics"),
    ];

    public bool Launch(PortableTool tool)
    {
        try
        {
            Process.Start(new ProcessStartInfo(tool.Executable) { UseShellExecute = true });
            _logger.Info($"PortableTools: launched {tool.Name}.");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"PortableTools: failed to launch {tool.Name}.", ex);
            return false;
        }
    }
}

public sealed class PortableTool
{
    public PortableTool(string name, string description, string executable, string category)
    {
        Name = name;
        Description = description;
        Executable = executable;
        Category = category;
    }

    public string Name { get; }
    public string Description { get; }
    public string Executable { get; }
    public string Category { get; }
}
