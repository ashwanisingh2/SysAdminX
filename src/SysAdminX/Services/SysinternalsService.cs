using System.Diagnostics;
using System.IO;
using System.Net.Http;

namespace SysAdminX.Services;

public sealed class SysinternalsService
{
    private readonly RollingFileLogger _logger;
    private readonly string _toolsDirectory;

    private static readonly SysinternalsTool[] KnownTools =
    [
        new("Process Explorer",  "procexp64.exe",  "procexp.exe",  "Advanced task manager showing full process tree, DLLs, handles."),
        new("Process Monitor",   "procmon64.exe",  "procmon.exe",  "Real-time file system, registry, and process/thread activity."),
        new("Autoruns",          "autoruns64.exe", "autoruns.exe", "Shows everything configured to run at startup."),
        new("TCPView",           "tcpview64.exe",  "tcpview.exe",  "Detailed listing of TCP and UDP endpoints."),
        new("BGInfo",            "bginfo64.exe",   "bginfo.exe",   "Displays system info on the desktop background."),
        new("Disk2Vhd",          "disk2vhd64.exe", "disk2vhd.exe", "Creates VHD/VHDX files from live disks."),
        new("Handle",            "handle64.exe",   "handle.exe",   "Command-line tool to see open handles on files."),
        new("ListDLLs",          "listdlls64.exe", "listdlls.exe", "Shows DLLs loaded into each process."),
        new("PsExec",            "psexec64.exe",   "psexec.exe",   "Execute programs on remote systems."),
        new("Strings",           "strings64.exe",  "strings.exe",  "Search executable images or files for ASCII/Unicode strings."),
        new("ZoomIt",            "zoomit64.exe",   "zoomit.exe",   "Screen zoom and annotation tool."),
    ];

    public SysinternalsService(RollingFileLogger logger, string? baseDirectory = null)
    {
        _logger = logger;
        baseDirectory ??= AppContext.BaseDirectory;
        _toolsDirectory = Path.Combine(baseDirectory, "Sysinternals");
    }

    public string ToolsDirectory => _toolsDirectory;

    public Task<List<SysinternalsToolStatus>> GetToolStatusesAsync(CancellationToken ct = default)
        => Task.Run(() => GetToolStatuses(), ct);

    private List<SysinternalsToolStatus> GetToolStatuses()
    {
        Directory.CreateDirectory(_toolsDirectory);
        return KnownTools.Select(tool =>
        {
            var exe64 = Path.Combine(_toolsDirectory, tool.Exe64);
            var exe32 = Path.Combine(_toolsDirectory, tool.Exe32);
            var foundPath = File.Exists(exe64) ? exe64 : File.Exists(exe32) ? exe32 : null;
            return new SysinternalsToolStatus
            {
                Tool = tool,
                IsAvailable = foundPath is not null,
                ExePath = foundPath
            };
        }).ToList();
    }

    public bool Launch(SysinternalsToolStatus status)
    {
        if (status.ExePath is null || !File.Exists(status.ExePath))
        {
            _logger.Warn($"Sysinternals: cannot launch {status.Tool.Name} — not found at {status.ExePath}");
            return false;
        }
        try
        {
            Process.Start(new ProcessStartInfo(status.ExePath) { UseShellExecute = true });
            _logger.Info($"Sysinternals: launched {status.Tool.Name}.");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"Sysinternals: failed to launch {status.Tool.Name}.", ex);
            return false;
        }
    }

    public void OpenToolsFolder()
    {
        Directory.CreateDirectory(_toolsDirectory);
        try { Process.Start(new ProcessStartInfo(_toolsDirectory) { UseShellExecute = true }); }
        catch (Exception ex) { _logger.Error("Sysinternals: could not open tools folder.", ex); }
    }

    public async Task<bool> DownloadToolAsync(
        SysinternalsToolStatus status,
        IProgress<string>? progress = null,
        CancellationToken ct = default)
    {
        // Sysinternals Live: https://live.sysinternals.com/<exe>
        Directory.CreateDirectory(_toolsDirectory);
        var exeName = status.Tool.Exe64;
        var url = $"https://live.sysinternals.com/{exeName}";
        var dest = Path.Combine(_toolsDirectory, exeName);

        try
        {
            progress?.Report($"Downloading {exeName} from live.sysinternals.com...");
            _logger.Info($"Sysinternals: downloading {exeName}.");
            using var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(60);
            client.DefaultRequestHeaders.Add("User-Agent", "SysAdminX/1.0");
            var bytes = await client.GetByteArrayAsync(url, ct).ConfigureAwait(false);
            await File.WriteAllBytesAsync(dest, bytes, ct).ConfigureAwait(false);
            status.ExePath = dest;
            status.IsAvailable = true;
            _logger.Info($"Sysinternals: downloaded {exeName} ({bytes.Length / 1024} KB).");
            progress?.Report($"Downloaded {exeName} successfully.");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"Sysinternals: download failed for {exeName}.", ex);
            progress?.Report($"Download failed: {ex.Message}");
            return false;
        }
    }
}

// ── Models ───────────────────────────────────────────────────────────────────

public sealed record SysinternalsTool(
    string Name,
    string Exe64,
    string Exe32,
    string Description);

public sealed class SysinternalsToolStatus
{
    public SysinternalsTool Tool { get; set; } = null!;
    public bool IsAvailable { get; set; }
    public string? ExePath { get; set; }
    public string StatusText => IsAvailable ? "Available" : "Not downloaded";
}
