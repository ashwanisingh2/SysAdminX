using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace SysAdminX.Services;

public sealed class WingetService
{
    private readonly RollingFileLogger _logger;

    public WingetService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    // ── winget availability ─────────────────────────────────────────────────────

    public async Task<bool> IsAvailableAsync(CancellationToken ct = default)
    {
        try
        {
            var result = await RunWingetAsync("--version", ct).ConfigureAwait(false);
            return result.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    // ── Installed packages ──────────────────────────────────────────────────────

    public async Task<List<WingetPackage>> GetInstalledAsync(CancellationToken ct = default)
    {
        _logger.Info("Winget: listing installed packages.");
        var result = await RunWingetAsync(
            "list --accept-source-agreements --disable-interactivity", ct).ConfigureAwait(false);
        return ParsePackageTable(result.Output);
    }

    // ── Available upgrades ──────────────────────────────────────────────────────

    public async Task<List<WingetPackage>> GetUpgradesAsync(CancellationToken ct = default)
    {
        _logger.Info("Winget: checking upgrades.");
        var result = await RunWingetAsync(
            "upgrade --include-unknown --accept-source-agreements --disable-interactivity", ct).ConfigureAwait(false);
        return ParsePackageTable(result.Output);
    }

    // ── Search ──────────────────────────────────────────────────────────────────

    public async Task<List<WingetPackage>> SearchAsync(string query, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        _logger.Info($"Winget: search '{query}'.");
        var result = await RunWingetAsync(
            $"search \"{query}\" --accept-source-agreements --disable-interactivity", ct).ConfigureAwait(false);
        return ParsePackageTable(result.Output);
    }

    // ── Upgrade a single package ────────────────────────────────────────────────

    public async Task<WingetOperationResult> UpgradeAsync(string packageId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(packageId))
            return new WingetOperationResult { Success = false, Output = "Package ID cannot be empty." };

        _logger.Info($"Winget: upgrading '{packageId}'.");
        var result = await RunWingetAsync(
            $"upgrade --id \"{packageId}\" --exact --silent --accept-package-agreements --accept-source-agreements --disable-interactivity", ct)
            .ConfigureAwait(false);

        var success = result.ExitCode == 0;
        _logger.Info($"Winget upgrade '{packageId}': {(success ? "success" : "failed")} (exit {result.ExitCode}).");
        return new WingetOperationResult
        {
            Success = success,
            Output = success ? result.Output : DescribeExit(result.ExitCode, result.Output)
        };
    }

    // ── Upgrade all ─────────────────────────────────────────────────────────────

    public async Task<WingetOperationResult> UpgradeAllAsync(CancellationToken ct = default)
    {
        _logger.Info("Winget: upgrading all packages.");
        var result = await RunWingetAsync(
            "upgrade --all --silent --accept-package-agreements --accept-source-agreements --disable-interactivity", ct)
            .ConfigureAwait(false);

        var success = result.ExitCode == 0;
        _logger.Info($"Winget upgrade all: {(success ? "success" : "failed")} (exit {result.ExitCode}).");
        return new WingetOperationResult
        {
            Success = success,
            Output = success ? result.Output : DescribeExit(result.ExitCode, result.Output)
        };
    }

    // ── Runner ──────────────────────────────────────────────────────────────────

    private async Task<(int ExitCode, string Output)> RunWingetAsync(string args, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "winget",
            Arguments = args,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Could not start winget process. Is 'App Installer' installed?");

        var stdOutTask = proc.StandardOutput.ReadToEndAsync(ct);
        var stdErrTask = proc.StandardError.ReadToEndAsync(ct);
        await proc.WaitForExitAsync(ct).ConfigureAwait(false);

        var stdout = await stdOutTask.ConfigureAwait(false);
        var stderr = await stdErrTask.ConfigureAwait(false);
        var combined = string.IsNullOrWhiteSpace(stderr) ? stdout : $"{stdout}\n{stderr}";
        return (proc.ExitCode, combined);
    }

    private static string DescribeExit(int exitCode, string rawOutput)
    {
        // Surface a useful tail of winget's own message when available.
        var tail = string.Join(" ", CleanLines(rawOutput).TakeLast(4)).Trim();
        var hint = (uint)exitCode switch
        {
            0x8A150062 => "No applicable upgrade found (package may already be current or has no known upgrade path).",
            0x8A15002B => "No installed package matched the given id.",
            0x8A150011 => "A newer version is already installed.",
            _ => null
        };
        var msg = $"winget exited with code 0x{(uint)exitCode:X8}.";
        if (hint is not null) msg += " " + hint;
        if (!string.IsNullOrWhiteSpace(tail)) msg += " Details: " + tail;
        return msg;
    }

    // ── Parser ──────────────────────────────────────────────────────────────────

    private static List<WingetPackage> ParsePackageTable(string output)
        => WingetOutputParser.Parse(output);

    private static IReadOnlyList<string> CleanLines(string output)
        => WingetOutputParser.CleanLines(output);
}

// ── Models ───────────────────────────────────────────────────────────────────────

public sealed class WingetPackage
{
    public string Name { get; set; } = string.Empty;
    public string Id { get; set; } = string.Empty;
    public string InstalledVersion { get; set; } = string.Empty;
    public string AvailableVersion { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public bool HasUpdate => !string.IsNullOrWhiteSpace(AvailableVersion);
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? Id : Name;
}

public sealed class WingetOperationResult
{
    public bool Success { get; set; }
    public string Output { get; set; } = string.Empty;
}
