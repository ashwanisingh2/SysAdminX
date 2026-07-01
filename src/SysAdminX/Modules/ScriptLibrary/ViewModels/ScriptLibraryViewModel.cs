using SysAdminX.Core;

namespace SysAdminX.Modules.ScriptLibrary.ViewModels
{
    public class ScriptLibraryViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "runbooks";
        public string Title => "ScriptLibrary";
        public string IconGlyph => "\uE948";
        public string Category => "Tools";
        public string Description => "Manage ScriptLibrary.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 230;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
