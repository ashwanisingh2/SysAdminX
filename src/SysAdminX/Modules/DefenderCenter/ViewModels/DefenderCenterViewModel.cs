using SysAdminX.Core;

namespace SysAdminX.Modules.DefenderCenter.ViewModels
{
    public class DefenderCenterViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "defender";
        public string Title => "DefenderCenter";
        public string IconGlyph => "\uE713";
        public string Category => "Security";
        public string Description => "Manage DefenderCenter.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 130;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
