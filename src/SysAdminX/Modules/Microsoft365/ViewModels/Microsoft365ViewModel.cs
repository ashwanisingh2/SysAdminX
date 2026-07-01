using SysAdminX.Core;
using System.Collections.ObjectModel;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.Microsoft365.ViewModels;

public sealed class Microsoft365ViewModel : ObservableObject, IModuleMetadata
{
    private readonly Microsoft365Service _service;
    private readonly RollingFileLogger _logger;
    private string _statusMessage = "Open an admin portal or copy a PowerShell connection snippet.";

    public Microsoft365ViewModel(Microsoft365Service service, RollingFileLogger logger)
    {
        _service = service;
        _logger = logger;
        Portals = new ObservableCollection<M365Portal>(_service.GetPortals());
        Snippets = new ObservableCollection<M365Snippet>(_service.GetPowerShellSnippets());
        OpenPortalCommand = new RelayCommand(param => OpenPortal(param as M365Portal));
        CopyCommand = new RelayCommand(param => Copy(param as string));
    }

    public ObservableCollection<M365Portal> Portals { get; }
    public ObservableCollection<M365Snippet> Snippets { get; }
    public RelayCommand OpenPortalCommand { get; }
    public RelayCommand CopyCommand { get; }

    public bool OfflineMode => _service.OfflineMode;
    public string ModeText => OfflineMode
        ? "Offline Mode is on. Portal links are disabled; PowerShell snippets can still be copied."
        : "Portal links open in your default browser. PowerShell snippets run in an elevated PowerShell session.";

    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    private void OpenPortal(M365Portal? portal)
    {
        if (portal is null) return;
        if (OfflineMode)
        {
            StatusMessage = "Offline Mode is on. Disable it in Settings to open portals.";
            return;
        }
        StatusMessage = _service.OpenPortal(portal)
            ? $"Opened {portal.Name}."
            : $"Could not open {portal.Name}.";
    }

    private void Copy(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        try
        {
            System.Windows.Clipboard.SetText(text);
            StatusMessage = "Snippet copied to clipboard.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Copy failed: {ex.Message}";
            _logger.Warn($"M365 clipboard copy failed: {ex.Message}");
        }
    }

    public string Id => "Microsoft365";
    public string Title => "Microsoft365";
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    public string Description => "Microsoft365 module.";
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
