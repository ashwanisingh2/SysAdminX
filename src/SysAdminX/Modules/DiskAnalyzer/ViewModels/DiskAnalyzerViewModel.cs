using SysAdminX.Core;

namespace SysAdminX.Modules.DiskAnalyzer.ViewModels
{
    public class DiskAnalyzerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "diskanalyzer";
        public string Title => "DiskAnalyzer";
        public string IconGlyph => "\uE94B";
        public string Category => "Management";
        public string Description => "Manage DiskAnalyzer.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 80;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
