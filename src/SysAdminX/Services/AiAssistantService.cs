using System.Text.RegularExpressions;
using SysAdminX.Models;

namespace SysAdminX.Services;

/// <summary>
/// Offline-first assistant. Uses a local rule engine for troubleshooting
/// suggestions and a PowerShell command generator so it works with no
/// internet and no API key. Optionally routes questions to Google Gemini
/// when the user activates an online provider. Respects Offline Mode.
/// </summary>
public sealed class AiAssistantService
{
    private readonly RollingFileLogger _logger;
    private readonly SettingsService _settingsService;
    private readonly GeminiService _geminiService;
    private readonly OllamaService _ollamaService;

    public AiAssistantService(RollingFileLogger logger, SettingsService settingsService, GeminiService geminiService, OllamaService ollamaService)
    {
        _logger = logger;
        _settingsService = settingsService;
        _geminiService = geminiService;
        _ollamaService = ollamaService;
    }

    public bool OfflineMode => _settingsService.Settings.OfflineMode;

    /// <summary>True when a cloud/local provider is selected, ready, and Offline Mode is off.</summary>
    public bool IsOnlineActive
    {
        get
        {
            if (OfflineMode) return false;
            return _settingsService.Settings.AiProvider switch
            {
                AiProvider.Gemini => _settingsService.HasGeminiApiKey,
                AiProvider.Ollama => true, // reachability is checked at call time
                _ => false
            };
        }
    }

    // ── Online troubleshooting (Gemini or Ollama) ────────────────────────────

    public async Task<AssistantResponse> AskOnlineAsync(string prompt, CancellationToken ct = default)
    {
        var provider = _settingsService.Settings.AiProvider;
        AiResult result;

        if (provider == AiProvider.Ollama)
        {
            result = await _ollamaService.AskAsync(
                _settingsService.Settings.OllamaEndpoint,
                _settingsService.Settings.OllamaModel,
                prompt, ct).ConfigureAwait(false);
        }
        else
        {
            var geminiResult = await _geminiService.AskAsync(
                _settingsService.GetGeminiApiKey() ?? string.Empty,
                _settingsService.Settings.GeminiModel,
                prompt, ct).ConfigureAwait(false);
            result = geminiResult.Success ? AiResult.Ok(geminiResult.Text) : AiResult.Fail(geminiResult.Text);
        }

        if (!result.Success)
        {
            // Graceful fallback to the offline knowledge base.
            var offline = Ask(prompt);
            offline.Answer = $"[Online AI unavailable, showing offline suggestion] {result.Text}\n\n{offline.Answer}";
            return offline;
        }

        return new AssistantResponse
        {
            Answer = result.Text,
            Commands = ExtractCommands(result.Text)
        };
    }

    private static List<string> ExtractCommands(string markdown)
    {
        var commands = new List<string>();
        // Pull fenced code blocks (```...```), keeping their inner lines.
        foreach (Match block in Regex.Matches(markdown, "```[a-zA-Z]*\\s*(.*?)```", RegexOptions.Singleline))
        {
            var code = block.Groups[1].Value.Trim();
            if (!string.IsNullOrWhiteSpace(code))
                commands.Add(code);
        }
        return commands;
    }

    // ── Troubleshooting suggestions ──────────────────────────────────────────

    public AssistantResponse Ask(string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return new AssistantResponse { Answer = "Ask me about a Windows problem, e.g. \"slow boot\", \"high CPU\", \"no internet\", \"disk full\"." };

        var normalized = prompt.ToLowerInvariant();
        _logger.Info($"AI Assistant query: {prompt}");

        var matches = KnowledgeBase
            .Where(entry => entry.Keywords.Any(k => normalized.Contains(k)))
            .OrderByDescending(entry => entry.Keywords.Count(k => normalized.Contains(k)))
            .ToList();

        if (matches.Count == 0)
        {
            return new AssistantResponse
            {
                Answer = "I don't have a specific offline playbook for that yet. Try keywords like: slow, cpu, memory, ram, disk, network, internet, dns, update, boot, startup, bluescreen, printer, service.",
                Commands = []
            };
        }

        var top = matches[0];
        return new AssistantResponse
        {
            Answer = top.Answer,
            Steps = top.Steps.ToList(),
            Commands = top.Commands.ToList()
        };
    }

    // ── PowerShell command generator ─────────────────────────────────────────

    public List<GeneratedCommand> GenerateCommands(string intent)
    {
        if (string.IsNullOrWhiteSpace(intent))
            return [];

        var normalized = intent.ToLowerInvariant();
        var results = new List<GeneratedCommand>();

        foreach (var gen in CommandGenerators)
        {
            if (gen.Keywords.Any(k => normalized.Contains(k)))
                results.Add(new GeneratedCommand { Description = gen.Description, Command = gen.Command });
        }

        if (results.Count == 0)
        {
            results.Add(new GeneratedCommand
            {
                Description = "No exact match. Here is a safe starting point to explore.",
                Command = "Get-Help about_Commands"
            });
        }

        return results;
    }

    // ── Offline knowledge base ───────────────────────────────────────────────

    private static readonly List<KbEntry> KnowledgeBase =
    [
        new()
        {
            Keywords = ["slow", "lag", "sluggish", "performance", "hang"],
            Answer = "System slowness is usually caused by high CPU/RAM usage, too many startup apps, low disk space, or a failing disk.",
            Steps =
            [
                "Open Windows Health and check CPU and RAM usage.",
                "Review the Top Startup Apps list — disable anything unnecessary.",
                "Check free disk space; below 15% free can slow the system.",
                "Run Live Diagnostics for a full picture."
            ],
            Commands =
            [
                "Get-Process | Sort-Object CPU -Descending | Select-Object -First 10",
                "Get-CimInstance Win32_StartupCommand | Select-Object Name, Command, Location"
            ]
        },
        new()
        {
            Keywords = ["cpu", "processor", "100%"],
            Answer = "High CPU usage points to a runaway process, malware, or Windows Update working in the background.",
            Steps =
            [
                "Identify the top CPU-consuming process.",
                "If it is unknown, research the process name before ending it.",
                "Check for pending Windows Updates that may be indexing/installing."
            ],
            Commands =
            [
                "Get-Process | Sort-Object CPU -Descending | Select-Object -First 10 Name, CPU, Id"
            ]
        },
        new()
        {
            Keywords = ["memory", "ram", "leak"],
            Answer = "High memory usage can come from a memory-leaking app or simply too many programs open.",
            Steps =
            [
                "Find the top memory-consuming processes.",
                "Restart the offending application.",
                "Consider adding RAM if usage is consistently above 85%."
            ],
            Commands =
            [
                "Get-Process | Sort-Object WS -Descending | Select-Object -First 10 Name, @{N='RAM(MB)';E={[math]::Round($_.WS/1MB)}}"
            ]
        },
        new()
        {
            Keywords = ["disk full", "disk space", "storage", "space", "cleanup"],
            Answer = "Low disk space slows Windows and can prevent updates. Clean temp files and old data.",
            Steps =
            [
                "Run Disk Cleanup (cleanmgr).",
                "Clear the Windows temp folder.",
                "Uninstall unused apps via Software Manager / Winget."
            ],
            Commands =
            [
                "cleanmgr /sagerun:1",
                "Remove-Item -Path $env:TEMP\\* -Recurse -Force -ErrorAction SilentlyContinue",
                "Get-CimInstance Win32_LogicalDisk -Filter 'DriveType=3' | Select-Object DeviceID, @{N='Free(GB)';E={[math]::Round($_.FreeSpace/1GB,1)}}"
            ]
        },
        new()
        {
            Keywords = ["internet", "network", "no connection", "offline", "wifi"],
            Answer = "No internet is usually a DNS, gateway, or adapter issue. Diagnose from the outside in.",
            Steps =
            [
                "Open the Network module and check adapter status.",
                "Ping your gateway, then ping 8.8.8.8, then resolve a domain.",
                "If ping works but names fail, it is a DNS problem."
            ],
            Commands =
            [
                "Test-NetConnection -ComputerName 8.8.8.8",
                "ipconfig /flushdns",
                "Get-DnsClientServerAddress -AddressFamily IPv4"
            ]
        },
        new()
        {
            Keywords = ["dns", "name resolution", "cannot resolve"],
            Answer = "DNS problems mean IPs work but website names don't. Flush the cache and verify DNS servers.",
            Steps =
            [
                "Flush the DNS resolver cache.",
                "Verify the configured DNS servers are reachable.",
                "Try a public DNS like 8.8.8.8 or 1.1.1.1 temporarily."
            ],
            Commands =
            [
                "ipconfig /flushdns",
                "Resolve-DnsName www.microsoft.com"
            ]
        },
        new()
        {
            Keywords = ["update", "windows update", "patch"],
            Answer = "Windows Update issues can often be fixed by resetting the update components.",
            Steps =
            [
                "Check pending updates in Windows Health.",
                "Restart the Windows Update service.",
                "Run the built-in troubleshooter if the reset does not help."
            ],
            Commands =
            [
                "Get-Service wuauserv | Restart-Service -Force",
                "Get-WindowsUpdateLog"
            ]
        },
        new()
        {
            Keywords = ["boot", "startup", "slow boot", "takes long to start"],
            Answer = "Slow boot is usually too many startup programs or a failing disk.",
            Steps =
            [
                "Review Top Startup Apps in Windows Health.",
                "Disable non-essential startup entries.",
                "Check disk health via Live Diagnostics."
            ],
            Commands =
            [
                "Get-CimInstance Win32_StartupCommand | Select-Object Name, Command, Location"
            ]
        },
        new()
        {
            Keywords = ["bluescreen", "bsod", "crash", "blue screen"],
            Answer = "Blue screens are usually driver, hardware, or memory faults. Check recent changes and event logs.",
            Steps =
            [
                "Note the STOP code shown on the blue screen.",
                "Update or roll back recently changed drivers.",
                "Run a memory diagnostic and check the System event log."
            ],
            Commands =
            [
                "Get-WinEvent -LogName System -MaxEvents 50 | Where-Object {$_.LevelDisplayName -eq 'Error'}",
                "mdsched.exe"
            ]
        },
        new()
        {
            Keywords = ["printer", "print", "spooler"],
            Answer = "Print problems are often a stuck print spooler service or a bad queue.",
            Steps =
            [
                "Restart the Print Spooler service.",
                "Clear the stuck print queue.",
                "Re-add the printer if it still fails."
            ],
            Commands =
            [
                "Restart-Service -Name Spooler -Force",
                "Get-Printer | Format-Table Name, DriverName, PortName"
            ]
        },
        new()
        {
            Keywords = ["service", "stopped", "not running"],
            Answer = "A stopped service can break features. Find it, check its state, and restart it.",
            Steps =
            [
                "List services and find the stopped one.",
                "Check its start mode and dependencies.",
                "Start or restart the service."
            ],
            Commands =
            [
                "Get-Service | Where-Object {$_.Status -eq 'Stopped' -and $_.StartType -eq 'Automatic'}"
            ]
        },
        new()
        {
            Keywords = ["malware", "virus", "infected", "defender"],
            Answer = "For suspected malware, run a full Defender scan and review autoruns and network connections.",
            Steps =
            [
                "Run a full Microsoft Defender scan.",
                "Review startup entries (Autoruns via Sysinternals module).",
                "Check unexpected outbound connections (TCPView)."
            ],
            Commands =
            [
                "Start-MpScan -ScanType FullScan",
                "Get-MpThreat"
            ]
        }
    ];

    private sealed class KbEntry
    {
        public string[] Keywords { get; set; } = [];
        public string Answer { get; set; } = string.Empty;
        public string[] Steps { get; set; } = [];
        public string[] Commands { get; set; } = [];
    }

    // ── Command generator table ──────────────────────────────────────────────

    private static readonly List<CmdGen> CommandGenerators =
    [
        new(["list process", "show process", "running process", "processes"],
            "List running processes by CPU", "Get-Process | Sort-Object CPU -Descending | Select-Object -First 20 Name, CPU, Id"),
        new(["disk", "drive", "free space"],
            "Show disk free space", "Get-CimInstance Win32_LogicalDisk -Filter 'DriveType=3' | Select-Object DeviceID, @{N='Free(GB)';E={[math]::Round($_.FreeSpace/1GB,1)}}, @{N='Size(GB)';E={[math]::Round($_.Size/1GB,1)}}"),
        new(["ip", "ipconfig", "network config", "adapter"],
            "Show IP configuration", "Get-NetIPConfiguration | Format-List"),
        new(["restart service", "restart the service"],
            "Restart a service (replace ServiceName)", "Restart-Service -Name 'ServiceName' -Force"),
        new(["stop service"],
            "Stop a service (replace ServiceName)", "Stop-Service -Name 'ServiceName' -Force"),
        new(["start service"],
            "Start a service (replace ServiceName)", "Start-Service -Name 'ServiceName'"),
        new(["installed app", "installed software", "list software", "installed program"],
            "List installed software", "Get-ItemProperty HKLM:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\* | Select-Object DisplayName, DisplayVersion, Publisher | Where-Object DisplayName"),
        new(["uptime", "last boot"],
            "Show system uptime", "(Get-Date) - (Get-CimInstance Win32_OperatingSystem).LastBootUpTime"),
        new(["user", "local user", "accounts"],
            "List local user accounts", "Get-LocalUser | Format-Table Name, Enabled, LastLogon"),
        new(["firewall"],
            "Show firewall profile status", "Get-NetFirewallProfile | Format-Table Name, Enabled"),
        new(["event", "error log", "logs"],
            "Show recent system errors", "Get-WinEvent -LogName System -MaxEvents 30 | Where-Object {$_.LevelDisplayName -eq 'Error'} | Format-Table TimeCreated, Id, Message -Wrap"),
        new(["flush dns", "clear dns"],
            "Flush DNS cache", "ipconfig /flushdns"),
        new(["ping", "test connection"],
            "Test connectivity (replace host)", "Test-NetConnection -ComputerName 'example.com' -InformationLevel Detailed"),
        new(["restart", "reboot"],
            "Restart the computer", "Restart-Computer -Force"),
        new(["shutdown"],
            "Shut down the computer", "Stop-Computer -Force"),
        new(["scan", "sfc", "corrupt", "system file"],
            "Scan and repair system files", "sfc /scannow"),
        new(["dism", "image repair"],
            "Repair the Windows image", "DISM /Online /Cleanup-Image /RestoreHealth"),
    ];

    private sealed record CmdGen(string[] Keywords, string Description, string Command);
}

// ── Public response models ─────────────────────────────────────────────────────

public sealed class AssistantResponse
{
    public string Answer { get; set; } = string.Empty;
    public List<string> Steps { get; set; } = [];
    public List<string> Commands { get; set; } = [];
}

public sealed class GeneratedCommand
{
    public string Description { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
}
