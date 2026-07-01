using SysAdminX.Core;

namespace SysAdminX.Modules.ScheduledTasksManager.ViewModels
{
    public class ScheduledTasksManagerViewModel : ObservableObject, IModuleMetadata
    {
        public string Id => "tasks";
        public string Title => "ScheduledTasksManager";
        public string IconGlyph => "\uE8F2";
        public string Category => "Management";
        public string Description => "Manage ScheduledTasksManager.";
        public bool RequiresAdministrator => false;
        public int SortOrder => 20;
        public RiskLevel Risk => RiskLevel.Low;
    }
}
