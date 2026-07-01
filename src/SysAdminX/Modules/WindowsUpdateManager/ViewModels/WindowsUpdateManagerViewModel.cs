using SysAdminX.Core;

namespace SysAdminX.Modules.WindowsUpdateManager.ViewModels
{
    public class WindowsUpdateManagerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "wu";
        public string Title => "WindowsUpdateManager";
        public string IconGlyph => "\uE914";
        public string Category => "Management";
        public string Description => "Manage WindowsUpdateManager.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 40;
        public RiskLevel Risk => RiskLevel.High;
    }
}
