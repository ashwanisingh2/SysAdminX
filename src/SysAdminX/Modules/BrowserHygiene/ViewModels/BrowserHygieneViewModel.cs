using SysAdminX.Core;

namespace SysAdminX.Modules.BrowserHygiene.ViewModels
{
    public class BrowserHygieneViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "browser";
        public string Title => "BrowserHygiene";
        public string IconGlyph => "\uE748";
        public string Category => "Security";
        public string Description => "Manage BrowserHygiene.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 150;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
