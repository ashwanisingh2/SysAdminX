using SysAdminX.Core;

namespace SysAdminX.Modules.BsodAnalyzer.ViewModels
{
    public class BsodAnalyzerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "bsod";
        public string Title => "BsodAnalyzer";
        public string IconGlyph => "\uEA39";
        public string Category => "Diagnostics";
        public string Description => "Manage BsodAnalyzer.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 110;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
