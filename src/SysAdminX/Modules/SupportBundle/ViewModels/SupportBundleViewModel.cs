using SysAdminX.Core;

namespace SysAdminX.Modules.SupportBundle.ViewModels
{
    public class SupportBundleViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "supportbundle";
        public string Title => "SupportBundle";
        public string IconGlyph => "\uE14E";
        public string Category => "Diagnostics";
        public string Description => "Manage SupportBundle.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 220;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
