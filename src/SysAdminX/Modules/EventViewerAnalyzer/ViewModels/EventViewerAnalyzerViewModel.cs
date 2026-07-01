using SysAdminX.Core;

namespace SysAdminX.Modules.EventViewerAnalyzer.ViewModels
{
    public class EventViewerAnalyzerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "events";
        public string Title => "EventViewerAnalyzer";
        public string IconGlyph => "\uE9F4";
        public string Category => "Diagnostics";
        public string Description => "Manage EventViewerAnalyzer.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 30;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
