using SysAdminX.Core;

namespace SysAdminX.Modules.InventoryRmmExport.ViewModels
{
    public class InventoryRmmExportViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "rmm";
        public string Title => "InventoryRmmExport";
        public string IconGlyph => "\uEC6D";
        public string Category => "Enterprise";
        public string Description => "Manage InventoryRmmExport.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 200;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
