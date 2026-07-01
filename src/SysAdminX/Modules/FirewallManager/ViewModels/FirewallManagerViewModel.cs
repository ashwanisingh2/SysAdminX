using SysAdminX.Core;

namespace SysAdminX.Modules.FirewallManager.ViewModels
{
    public class FirewallManagerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "firewall";
        public string Title => "FirewallManager";
        public string IconGlyph => "\uE1E2";
        public string Category => "Security";
        public string Description => "Manage FirewallManager.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 120;
        public RiskLevel Risk => RiskLevel.Medium;
    }
}
