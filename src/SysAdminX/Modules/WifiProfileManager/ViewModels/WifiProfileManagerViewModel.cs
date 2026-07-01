using SysAdminX.Core;

namespace SysAdminX.Modules.WifiProfileManager.ViewModels
{
    public class WifiProfileManagerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "wifi";
        public string Title => "WifiProfileManager";
        public string IconGlyph => "\uE701";
        public string Category => "Network";
        public string Description => "Manage WifiProfileManager.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 70;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
