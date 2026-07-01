using System.Diagnostics;

namespace SysAdminX.Services;

/// <summary>
/// Launches Windows built-in remote assistance tools. No third-party agents
/// or outbound data transfer — everything uses tools already on the machine.
/// </summary>
public sealed class RemoteSupportService
{
    private readonly RollingFileLogger _logger;

    public RemoteSupportService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public List<RemoteTool> GetTools() =>
    [
        new("Remote Desktop (mstsc)", "Connect to a remote computer over RDP.", "mstsc.exe", ""),
        new("Quick Assist", "Microsoft Quick Assist for screen sharing and remote help.", "quickassist.exe", ""),
        new("Remote Assistance (msra)", "Windows Remote Assistance invitation/offer.", "msra.exe", ""),
        new("Computer Management", "Manage a local or remote computer (services, users, shares).", "compmgmt.msc", ""),
        new("Event Viewer", "Inspect local or remote event logs.", "eventvwr.msc", ""),
        new("Services", "View and control Windows services.", "services.msc", ""),
    ];

    public bool Launch(RemoteTool tool, string? target = null)
    {
        try
        {
            var args = tool.Arguments;
            // For RDP, allow /v:<target>
            if (!string.IsNullOrWhiteSpace(target) && tool.Executable.Equals("mstsc.exe", StringComparison.OrdinalIgnoreCase))
                args = $"/v:{target}";

            var psi = new ProcessStartInfo
            {
                FileName = tool.Executable,
                Arguments = args,
                UseShellExecute = true
            };
            Process.Start(psi);
            _logger.Info($"RemoteSupport: launched {tool.Name}{(string.IsNullOrWhiteSpace(target) ? "" : $" -> {target}")}.");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"RemoteSupport: failed to launch {tool.Name}.", ex);
            return false;
        }
    }
}

public sealed class RemoteTool
{
    public RemoteTool(string name, string description, string executable, string arguments)
    {
        Name = name;
        Description = description;
        Executable = executable;
        Arguments = arguments;
    }

    public string Name { get; }
    public string Description { get; }
    public string Executable { get; }
    public string Arguments { get; }
    public bool AcceptsTarget => Executable.Equals("mstsc.exe", StringComparison.OrdinalIgnoreCase);
}
