using System.Diagnostics;
using Microsoft.Win32;

namespace SysAdminX.Services;

public sealed class SoftwareManagerService
{
    private readonly RollingFileLogger _logger;

    private static readonly (RegistryHive Hive, string Path)[] UninstallKeys =
    [
        (RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
        (RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
        (RegistryHive.CurrentUser,  @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
    ];

    public SoftwareManagerService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public Task<List<InstalledProgram>> GetInstalledProgramsAsync(CancellationToken ct = default)
        => Task.Run(() => GetInstalledPrograms(ct), ct);

    private List<InstalledProgram> GetInstalledPrograms(CancellationToken ct)
    {
        var byKey = new Dictionary<string, InstalledProgram>(StringComparer.OrdinalIgnoreCase);

        foreach (var (hive, path) in UninstallKeys)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
                using var uninstallKey = baseKey.OpenSubKey(path);
                if (uninstallKey is null) continue;

                foreach (var subName in uninstallKey.GetSubKeyNames())
                {
                    try
                    {
                        using var app = uninstallKey.OpenSubKey(subName);
                        if (app is null) continue;

                        var name = app.GetValue("DisplayName") as string;
                        if (string.IsNullOrWhiteSpace(name)) continue;

                        // Skip system components / updates
                        var systemComponent = app.GetValue("SystemComponent");
                        if (systemComponent is int sc && sc == 1) continue;
                        if (app.GetValue("ParentKeyName") is not null) continue;

                        var program = new InstalledProgram
                        {
                            Name = name.Trim(),
                            Version = app.GetValue("DisplayVersion") as string ?? string.Empty,
                            Publisher = app.GetValue("Publisher") as string ?? string.Empty,
                            InstallDate = FormatInstallDate(app.GetValue("InstallDate") as string),
                            UninstallString = app.GetValue("QuietUninstallString") as string
                                              ?? app.GetValue("UninstallString") as string
                                              ?? string.Empty,
                            EstimatedSizeKb = app.GetValue("EstimatedSize") is int size ? size : 0
                        };

                        var dedupeKey = $"{program.Name}|{program.Version}";
                        byKey.TryAdd(dedupeKey, program);
                    }
                    catch { /* skip malformed entry */ }
                }
            }
            catch (Exception ex)
            {
                _logger.Warn($"SoftwareManager: could not read {hive}\\{path}: {ex.Message}");
            }
        }

        return byKey.Values.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public bool Uninstall(InstalledProgram program)
    {
        if (string.IsNullOrWhiteSpace(program.UninstallString))
        {
            _logger.Warn($"SoftwareManager: no uninstall string for {program.Name}.");
            return false;
        }

        try
        {
            var (fileName, args) = SplitCommand(program.UninstallString);
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                UseShellExecute = true
            };
            Process.Start(psi);
            _logger.Info($"SoftwareManager: launched uninstaller for {program.Name}.");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"SoftwareManager: failed to launch uninstaller for {program.Name}.", ex);
            return false;
        }
    }

    private static (string FileName, string Args) SplitCommand(string command)
    {
        command = command.Trim();
        if (command.StartsWith('"'))
        {
            var end = command.IndexOf('"', 1);
            if (end > 0)
                return (command[1..end], command[(end + 1)..].Trim());
        }

        // MsiExec style or plain exe with args
        var spaceIdx = command.IndexOf(' ');
        if (spaceIdx > 0)
            return (command[..spaceIdx], command[(spaceIdx + 1)..].Trim());

        return (command, string.Empty);
    }

    private static string FormatInstallDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Length != 8)
            return string.Empty;
        if (DateTime.TryParseExact(raw, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out var date))
            return date.ToString("yyyy-MM-dd");
        return string.Empty;
    }
}

public sealed class InstalledProgram
{
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string Publisher { get; set; } = string.Empty;
    public string InstallDate { get; set; } = string.Empty;
    public string UninstallString { get; set; } = string.Empty;
    public int EstimatedSizeKb { get; set; }
    public string SizeDisplay => EstimatedSizeKb > 0
        ? (EstimatedSizeKb >= 1024 ? $"{EstimatedSizeKb / 1024.0:0.0} MB" : $"{EstimatedSizeKb} KB")
        : "--";
    public bool CanUninstall => !string.IsNullOrWhiteSpace(UninstallString);
}
