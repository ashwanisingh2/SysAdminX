using SysAdminX.Core;

namespace SysAdminX.Modules.FleetViewer.ViewModels
{
    public class FleetViewerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "fleet";
        public string Title => "FleetViewer";
        public string IconGlyph => "\uE716";
        public string Category => "Enterprise";
        public string Description => "Manage FleetViewer.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 210;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
