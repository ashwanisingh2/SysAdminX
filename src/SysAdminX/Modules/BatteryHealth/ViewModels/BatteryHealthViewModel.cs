using SysAdminX.Core;

namespace SysAdminX.Modules.BatteryHealth.ViewModels
{
    public class BatteryHealthViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "battery";
        public string Title => "BatteryHealth";
        public string IconGlyph => "\uEA21";
        public string Category => "Diagnostics";
        public string Description => "Manage BatteryHealth.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 100;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
