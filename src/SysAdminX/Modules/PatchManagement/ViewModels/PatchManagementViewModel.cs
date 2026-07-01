using SysAdminX.Core;

namespace SysAdminX.Modules.PatchManagement.ViewModels
{
    public class PatchManagementViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "patch";
        public string Title => "PatchManagement";
        public string IconGlyph => "\uE923";
        public string Category => "Enterprise";
        public string Description => "Manage PatchManagement.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 190;
        public RiskLevel Risk => RiskLevel.Medium;
    }
}
