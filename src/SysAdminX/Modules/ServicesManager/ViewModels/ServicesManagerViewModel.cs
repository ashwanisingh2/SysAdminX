using SysAdminX.Core;

namespace SysAdminX.Modules.ServicesManager.ViewModels
{
    public class ServicesManagerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "services";
        public string Title => "ServicesManager";
        public string IconGlyph => "\uEA07";
        public string Category => "Management";
        public string Description => "Manage ServicesManager.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 10;
        public RiskLevel Risk => RiskLevel.Medium;
    }
}
