using SysAdminX.Core;

namespace SysAdminX.Modules.RemotePowerShell.ViewModels
{
    public class RemotePowerShellViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "remoting";
        public string Title => "RemotePowerShell";
        public string IconGlyph => "\uE75F";
        public string Category => "Enterprise";
        public string Description => "Manage RemotePowerShell.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 180;
        public RiskLevel Risk => RiskLevel.High;
    }
}
