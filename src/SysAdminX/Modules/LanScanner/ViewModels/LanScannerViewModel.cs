using SysAdminX.Core;

namespace SysAdminX.Modules.LanScanner.ViewModels
{
    public class LanScannerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "lanscan";
        public string Title => "LanScanner";
        public string IconGlyph => "\uEE00";
        public string Category => "Network";
        public string Description => "Manage LanScanner.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 170;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
