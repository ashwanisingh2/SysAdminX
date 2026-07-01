using SysAdminX.Core;

namespace SysAdminX.Modules.BandwidthMonitor.ViewModels
{
    public class BandwidthMonitorViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "bandwidth";
        public string Title => "BandwidthMonitor";
        public string IconGlyph => "\uE9C4";
        public string Category => "Network";
        public string Description => "Manage BandwidthMonitor.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 160;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
