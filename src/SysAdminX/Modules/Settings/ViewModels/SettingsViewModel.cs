using SysAdminX.Core;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.Settings.ViewModels;

public sealed class SettingsViewModel : ObservableObject, IModuleMetadata
{
    private readonly SettingsService _settingsService;
    private readonly AppThemeService _themeService;
    private readonly AdminPrivilegeService _adminPrivilegeService;
    private readonly string _reportsDirectory;
    private readonly RollingFileLogger _logger;

    public SettingsViewModel(
        SettingsService settingsService,
        AppThemeService themeService,
        AdminPrivilegeService adminPrivilegeService,
        string reportsDirectory,
        RollingFileLogger logger)
    {
        _settingsService = settingsService;
        _themeService = themeService;
        _adminPrivilegeService = adminPrivilegeService;
        _reportsDirectory = reportsDirectory;
        _logger = logger;
        Languages = ["English", "Hindi"];
        OpenLogsFolderCommand = new RelayCommand(OpenLogsFolder, () => Directory.Exists(_logger.LogDirectory));
        OpenReportsFolderCommand = new RelayCommand(OpenReportsFolder, () => Directory.Exists(_reportsDirectory));
        ClearLogsCommand = new RelayCommand(ClearLogs);
        ClearReportsCommand = new RelayCommand(ClearReports);
        ResetSettingsCommand = new RelayCommand(ResetSettings);
    }

    public ObservableCollection<string> Languages { get; }
    public RelayCommand OpenLogsFolderCommand { get; }
    public RelayCommand OpenReportsFolderCommand { get; }
    public RelayCommand ClearLogsCommand { get; }
    public RelayCommand ClearReportsCommand { get; }
    public RelayCommand ResetSettingsCommand { get; }

    public string AppVersion => Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "1.0.0";
    public string RuntimeDescription => RuntimeInformation.FrameworkDescription;
    public string OsDescription => RuntimeInformation.OSDescription;
    public string ProcessArchitecture => RuntimeInformation.ProcessArchitecture.ToString();
    public string AdminStatus => _adminPrivilegeService.IsRunningAsAdministrator ? "Administrator" : "Standard user";
    public string LogFilePath => _logger.LogFilePath;
    public string ReportsDirectory => _reportsDirectory;
    public string SettingsPath => _settingsService.SettingsPath;

    public bool OfflineMode
    {
        get => _settingsService.Settings.OfflineMode;
        set
        {
            if (_settingsService.Settings.OfflineMode == value)
                return;
            _settingsService.Settings.OfflineMode = value;
            OnPropertyChanged();
            _settingsService.Save();
            _logger.Info($"Offline Mode set to {value}.");
        }
    }

    public bool SkipNetworkDiagnosticsInOfflineMode
    {
        get => _settingsService.Settings.SkipNetworkDiagnosticsInOfflineMode;
        set
        {
            if (_settingsService.Settings.SkipNetworkDiagnosticsInOfflineMode == value)
                return;
            _settingsService.Settings.SkipNetworkDiagnosticsInOfflineMode = value;
            OnPropertyChanged();
            _settingsService.Save();
            _logger.Info($"Skip Network Diagnostics in Offline Mode set to {value}.");
        }
    }

    public bool IsDarkTheme
    {
        get => _settingsService.Settings.Theme.Equals("Dark", StringComparison.OrdinalIgnoreCase);
        set
        {
            var theme = value ? "Dark" : "Light";
            if (_settingsService.Settings.Theme == theme)
                return;
            _settingsService.Settings.Theme = theme;
            OnPropertyChanged();
            _settingsService.Save();
            _themeService.ApplyTheme(value);
        }
    }

    public string SelectedLanguage
    {
        get => _settingsService.Settings.Language;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || _settingsService.Settings.Language == value)
                return;
            _settingsService.Settings.Language = value;
            OnPropertyChanged();
            _settingsService.Save();
            _logger.Info($"Language changed to {value} (stub). ");
        }
    }

    private void OpenLogsFolder() => OpenFolder(_logger.LogDirectory, "Logs");
    private void OpenReportsFolder() => OpenFolder(_reportsDirectory, "Reports");

    private void OpenFolder(string path, string label)
    {
        try
        {
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            _logger.Info($"Opened {label} folder from Settings: {path}");
        }
        catch (Exception ex)
        {
            _logger.Error($"Could not open {label} folder.", ex);
        }
    }

    private void ClearLogs()
    {
        try
        {
            Directory.CreateDirectory(_logger.LogDirectory);
            foreach (var file in Directory.EnumerateFiles(_logger.LogDirectory, "SysAdminX.log*"))
            {
                try { File.Delete(file); } catch { /* best effort */ }
            }
            _logger.Info("Logs cleared from Settings.");
        }
        catch (Exception ex)
        {
            _logger.Error("Could not clear logs.", ex);
        }
    }

    private void ClearReports()
    {
        try
        {
            Directory.CreateDirectory(_reportsDirectory);
            foreach (var file in Directory.EnumerateFiles(_reportsDirectory, "SysAdminX_Diagnostics_*.*"))
            {
                if (file.EndsWith(".html", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                    File.Delete(file);
            }
            _logger.Info("Diagnostic reports cleared from Settings.");
        }
        catch (Exception ex)
        {
            _logger.Error("Could not clear reports.", ex);
        }
    }

    private void ResetSettings()
    {
        _settingsService.ResetToDefaults();
        OnPropertyChanged(nameof(OfflineMode));
        OnPropertyChanged(nameof(SkipNetworkDiagnosticsInOfflineMode));
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(SelectedLanguage));
        _themeService.ApplyTheme(_settingsService.Settings.Theme);
    }

    public string Id => "Settings";
    public string Title => "Settings";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "Settings module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
