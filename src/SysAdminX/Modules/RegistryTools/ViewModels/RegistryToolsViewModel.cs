using SysAdminX.Core;

namespace SysAdminX.Modules.RegistryTools.ViewModels
{
    public class RegistryToolsViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "registry";
        public string Title => "RegistryTools";
        public string IconGlyph => "\uE823";
        public string Category => "Tools";
        public string Description => "Manage RegistryTools.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 90;
        public RiskLevel Risk => RiskLevel.High;
    }
}
