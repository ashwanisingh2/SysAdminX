using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.Security.ViewModels;

public sealed class SecurityViewModel : ObservableObject, IModuleMetadata
{
    private readonly SecurityService _securityService;
    private readonly CsvExportService _csvExport;
    private readonly RollingFileLogger _logger;

    private bool _isBusy;
    private string _statusMessage = "Run a baseline scan to review this machine's security posture.";
    private string _bitLockerStatus = "--";
    private string _uacStatus = "--";
    private string _rdpStatus = "--";
    private string _guestStatus = "--";

    public SecurityViewModel(SecurityService securityService, CsvExportService csvExport, RollingFileLogger logger)
    {
        _securityService = securityService;
        _csvExport = csvExport;
        _logger = logger;
        FirewallProfiles = [];
        LocalAdmins = [];
        SharedFolders = [];
        Services = [];
        RunScanCommand = new AsyncRelayCommand(RunScanAsync, () => !IsBusy);
        ExportServicesCommand = new RelayCommand(ExportServices, () => Services.Count > 0);
    }

    public ObservableCollection<FirewallProfileInfo> FirewallProfiles { get; }
    public ObservableCollection<string> LocalAdmins { get; }
    public ObservableCollection<SharedFolderInfo> SharedFolders { get; }
    public ObservableCollection<ServiceInfo> Services { get; }
    public AsyncRelayCommand RunScanCommand { get; }
    public RelayCommand ExportServicesCommand { get; }

    public bool IsBusy
    {
        get => _isBusy;
        private set { if (SetProperty(ref _isBusy, value)) RunScanCommand.RaiseCanExecuteChanged(); }
    }

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }
    public string BitLockerStatus { get => _bitLockerStatus; private set => SetProperty(ref _bitLockerStatus, value); }
    public string UacStatus { get => _uacStatus; private set => SetProperty(ref _uacStatus, value); }
    public string RdpStatus { get => _rdpStatus; private set => SetProperty(ref _rdpStatus, value); }
    public string GuestStatus { get => _guestStatus; private set => SetProperty(ref _guestStatus, value); }

    private async Task RunScanAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Running security baseline scan...";
            var baseline = await _securityService.RunBaselineAsync();

            FirewallProfiles.Clear();
            foreach (var p in baseline.FirewallProfiles) FirewallProfiles.Add(p);

            LocalAdmins.Clear();
            foreach (var a in baseline.LocalAdmins) LocalAdmins.Add(a);

            SharedFolders.Clear();
            foreach (var s in baseline.SharedFolders) SharedFolders.Add(s);

            Services.Clear();
            foreach (var s in baseline.Services) Services.Add(s);

            BitLockerStatus = baseline.BitLockerStatus;
            UacStatus = baseline.UacDisplay;
            RdpStatus = baseline.RdpDisplay;
            GuestStatus = baseline.GuestDisplay;

            StatusMessage = $"Scan complete. {FirewallProfiles.Count} firewall profile(s), {LocalAdmins.Count} admin(s), {SharedFolders.Count} share(s), {Services.Count} auto-start service(s).";
            ExportServicesCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Scan failed: {ex.Message}";
            _logger.Error("Security baseline scan failed.", ex);
        }
        finally { IsBusy = false; }
    }

    private void ExportServices()
    {
        var path = _csvExport.Export(Services, "AutoStartServices",
            ["DisplayName", "Name", "State", "StartMode", "PathName"]);
        StatusMessage = path is null
            ? "CSV export failed. Check logs."
            : $"Exported {Services.Count} service(s) to {path}";
        if (path is not null) _csvExport.OpenFile(path);
    }

    public string Id => "Security";
    public string Title => "Security";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "Security module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
