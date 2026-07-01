using System.Diagnostics;

namespace SysAdminX.Services;

/// <summary>
/// Admin quick-launch for Microsoft 365. Full Graph/Exchange automation needs
/// tenant app registration and MSAL sign-in, so this module provides curated
/// admin portal shortcuts and ready-to-run PowerShell connection snippets that
/// an admin can paste into an elevated PowerShell session.
/// </summary>
public sealed class Microsoft365Service
{
    private readonly RollingFileLogger _logger;
    private readonly SettingsService _settingsService;

    public Microsoft365Service(RollingFileLogger logger, SettingsService settingsService)
    {
        _logger = logger;
        _settingsService = settingsService;
    }

    public bool OfflineMode => _settingsService.Settings.OfflineMode;

    public List<M365Portal> GetPortals() =>
    [
        new("Microsoft 365 Admin Center", "https://admin.microsoft.com"),
        new("Entra ID (Azure AD)", "https://entra.microsoft.com"),
        new("Exchange Admin Center", "https://admin.exchange.microsoft.com"),
        new("Teams Admin Center", "https://admin.teams.microsoft.com"),
        new("SharePoint Admin Center", "https://admin.microsoft.com/sharepoint"),
        new("Intune / Endpoint Manager", "https://intune.microsoft.com"),
        new("Security Center", "https://security.microsoft.com"),
        new("Compliance Center", "https://compliance.microsoft.com"),
    ];

    public List<M365Snippet> GetPowerShellSnippets() =>
    [
        new("Install Graph module",
            "Install-Module Microsoft.Graph -Scope CurrentUser -Force"),
        new("Connect to Microsoft Graph",
            "Connect-MgGraph -Scopes 'User.Read.All','Group.Read.All','Directory.Read.All'"),
        new("List all users",
            "Get-MgUser -All | Select-Object DisplayName, UserPrincipalName, AccountEnabled"),
        new("Install Exchange Online module",
            "Install-Module ExchangeOnlineManagement -Scope CurrentUser -Force"),
        new("Connect to Exchange Online",
            "Connect-ExchangeOnline -UserPrincipalName admin@yourtenant.onmicrosoft.com"),
        new("List mailboxes",
            "Get-Mailbox -ResultSize Unlimited | Select-Object DisplayName, PrimarySmtpAddress"),
        new("List licenses (SKUs)",
            "Get-MgSubscribedSku | Select-Object SkuPartNumber, ConsumedUnits, @{N='Total';E={$_.PrepaidUnits.Enabled}}"),
        new("Connect to Microsoft Teams",
            "Connect-MicrosoftTeams"),
    ];

    public bool OpenPortal(M365Portal portal)
    {
        if (OfflineMode)
        {
            _logger.Info("M365: portal open blocked because Offline Mode is on.");
            return false;
        }
        try
        {
            Process.Start(new ProcessStartInfo(portal.Url) { UseShellExecute = true });
            _logger.Info($"M365: opened portal {portal.Name}.");
            return true;
        }
        catch (Exception ex)
        {
            _logger.Error($"M365: could not open portal {portal.Name}.", ex);
            return false;
        }
    }
}

public sealed class M365Portal
{
    public M365Portal(string name, string url) { Name = name; Url = url; }
    public string Name { get; }
    public string Url { get; }
}

public sealed class M365Snippet
{
    public M365Snippet(string description, string command) { Description = description; Command = command; }
    public string Description { get; }
    public string Command { get; }
}
