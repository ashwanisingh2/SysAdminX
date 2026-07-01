using System.IO;
using Microsoft.Win32;

namespace SysAdminX.Services;

/// <summary>
/// Lists startup entries from the registry Run keys and Startup folders, and
/// enables/disables them reversibly. Disabling moves a registry value into a
/// SysAdminX backup key (never deletes it), so it can always be restored.
/// </summary>
public sealed class StartupManagerService
{
    private const string DisabledSuffix = "_SysAdminX_Disabled";
    private readonly RollingFileLogger _logger;

    private static readonly (RegistryHive Hive, string Path, string Scope)[] RunKeys =
    [
        (RegistryHive.CurrentUser,  @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "User"),
        (RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "Machine"),
        (RegistryHive.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Machine (32-bit)"),
    ];

    public StartupManagerService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public Task<List<StartupEntry>> GetEntriesAsync(CancellationToken ct = default)
        => Task.Run(GetEntries, ct);

    private List<StartupEntry> GetEntries()
    {
        var entries = new List<StartupEntry>();

        foreach (var (hive, path, scope) in RunKeys)
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
                using var runKey = baseKey.OpenSubKey(path);
                if (runKey is not null)
                {
                    foreach (var name in runKey.GetValueNames())
                        entries.Add(new StartupEntry
                        {
                            Name = name,
                            Command = runKey.GetValue(name)?.ToString() ?? string.Empty,
                            Location = $"Registry\\{scope}",
                            Hive = hive,
                            KeyPath = path,
                            IsEnabled = true,
                            Kind = StartupKind.Registry
                        });
                }

                // Disabled backup key
                using var disabledKey = baseKey.OpenSubKey(path + DisabledSuffix);
                if (disabledKey is not null)
                {
                    foreach (var name in disabledKey.GetValueNames())
                        entries.Add(new StartupEntry
                        {
                            Name = name,
                            Command = disabledKey.GetValue(name)?.ToString() ?? string.Empty,
                            Location = $"Registry\\{scope}",
                            Hive = hive,
                            KeyPath = path,
                            IsEnabled = false,
                            Kind = StartupKind.Registry
                        });
                }
            }
            catch (Exception ex)
            {
                _logger.Warn($"StartupManager: could not read {hive}\\{path}: {ex.Message}");
            }
        }

        // Startup folders (files) — listed as read-only shortcuts.
        foreach (var folder in new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.Startup),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup)
        })
        {
            try
            {
                if (!Directory.Exists(folder)) continue;
                foreach (var file in Directory.GetFiles(folder))
                    entries.Add(new StartupEntry
                    {
                        Name = Path.GetFileNameWithoutExtension(file),
                        Command = file,
                        Location = "Startup folder",
                        IsEnabled = true,
                        Kind = StartupKind.Folder
                    });
            }
            catch (Exception ex)
            {
                _logger.Warn($"StartupManager: could not read startup folder {folder}: {ex.Message}");
            }
        }

        return entries.OrderBy(e => e.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public bool SetEnabled(StartupEntry entry, bool enable)
    {
        if (entry.Kind != StartupKind.Registry)
        {
            _logger.Warn($"StartupManager: cannot toggle non-registry entry '{entry.Name}'.");
            return false;
        }
        if (entry.IsEnabled == enable)
            return true;

        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(entry.Hive, RegistryView.Default);
            var fromPath = enable ? entry.KeyPath + DisabledSuffix : entry.KeyPath;
            var toPath = enable ? entry.KeyPath : entry.KeyPath + DisabledSuffix;

            using var fromKey = baseKey.OpenSubKey(fromPath, writable: true);
            using var toKey = baseKey.CreateSubKey(toPath, writable: true);
            if (fromKey is null || toKey is null)
                return false;

            var value = fromKey.GetValue(entry.Name);
            if (value is null)
                return false;

            toKey.SetValue(entry.Name, value);
            fromKey.DeleteValue(entry.Name, throwOnMissingValue: false);

            entry.IsEnabled = enable;
            _logger.Info($"StartupManager: {(enable ? "enabled" : "disabled")} startup entry '{entry.Name}'.");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"StartupManager: failed to toggle '{entry.Name}'. Admin rights may be required for machine-level entries.", ex);
            return false;
        }
    }
}

public enum StartupKind { Registry, Folder }

public sealed class StartupEntry
{
    public string Name { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public StartupKind Kind { get; set; }
    public RegistryHive Hive { get; set; }
    public string KeyPath { get; set; } = string.Empty;
    public string StatusText => IsEnabled ? "Enabled" : "Disabled";
    public bool CanToggle => Kind == StartupKind.Registry;
}
