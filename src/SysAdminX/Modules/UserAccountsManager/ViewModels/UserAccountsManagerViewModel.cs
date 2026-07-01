using SysAdminX.Core;

namespace SysAdminX.Modules.UserAccountsManager.ViewModels
{
    public class UserAccountsManagerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "users";
        public string Title => "UserAccountsManager";
        public string IconGlyph => "\uE716";
        public string Category => "Management";
        public string Description => "Manage UserAccountsManager.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 50;
        public RiskLevel Risk => RiskLevel.High;
    }
}
