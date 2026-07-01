using SysAdminX.Core;

namespace SysAdminX.Modules.DriverManager.ViewModels
{
    public class DriverManagerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "drivers";
        public string Title => "DriverManager";
        public string IconGlyph => "\uE946";
        public string Category => "Management";
        public string Description => "Manage DriverManager.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 60;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
