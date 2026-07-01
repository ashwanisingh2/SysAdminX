using System.IO;
using System.Text.Json;
using SysAdminX.Models;

namespace SysAdminX.Services;

public sealed class SettingsService
{
    private readonly RollingFileLogger _logger;
    private readonly string _settingsPath;

    public SettingsService(RollingFileLogger logger, string? baseDirectory = null)
    {
        _logger = logger;
        baseDirectory ??= AppContext.BaseDirectory;
        _settingsPath = ResolveWritableSettingsPath(
            Path.Combine(baseDirectory, "SysAdminX.settings.json"),
            Path.Combine(Path.GetTempPath(), "SysAdminX", "SysAdminX.settings.json"));
        Settings = Load();
    }

    public AppSettings Settings { get; private set; }

    public string SettingsPath => _settingsPath;

    private string ResolveWritableSettingsPath(string preferred, string fallback)
    {
        try
        {
            var directory = Path.GetDirectoryName(preferred);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            if (!File.Exists(preferred))
                File.WriteAllText(preferred, JsonSerializer.Serialize(new AppSettings(), new JsonSerializerOptions { WriteIndented = true }));

            using (File.Open(preferred, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
            {
            }

            return preferred;
        }
        catch (Exception ex)
        {
            _logger.Warn($"Could not use settings file next to the executable. Falling back to temp path. {ex.Message}");
            var directory = Path.GetDirectoryName(fallback);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);
            return fallback;
        }
    }

    public void ResetToDefaults()
    {
        Settings = new AppSettings();
        Save();
        _logger.Info("Settings reset to defaults.");
    }

    /// <summary>Returns the decrypted Gemini API key, or null if none is stored.</summary>
    public string? GetGeminiApiKey()
        => SecureStorage.Unprotect(Settings.GeminiApiKeyProtected);

    /// <summary>Encrypts and stores the Gemini API key (or clears it when null/empty), then saves.</summary>
    public void SetGeminiApiKey(string? plainKey)
    {
        Settings.GeminiApiKeyProtected = string.IsNullOrWhiteSpace(plainKey)
            ? null
            : SecureStorage.Protect(plainKey.Trim());
        Save();
        _logger.Info("Gemini API key updated (stored encrypted with DPAPI).");
    }

    public bool HasGeminiApiKey => !string.IsNullOrWhiteSpace(Settings.GeminiApiKeyProtected);

    public void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(Settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_settingsPath, json);
            _logger.Info("Settings saved.");
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to save settings.", ex);
        }
    }

    private AppSettings Load()
    {
        try
        {
            if (!File.Exists(_settingsPath))
            {
                var defaults = new AppSettings();
                File.WriteAllText(_settingsPath, JsonSerializer.Serialize(defaults, new JsonSerializerOptions { WriteIndented = true }));
                return defaults;
            }

            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            _logger.Error("Failed to load settings. Falling back to defaults.", ex);
            return new AppSettings();
        }
    }
}
