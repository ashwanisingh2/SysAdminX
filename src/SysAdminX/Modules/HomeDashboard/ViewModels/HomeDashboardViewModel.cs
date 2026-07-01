using System.Windows.Input;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX.Modules.HomeDashboard.ViewModels
{
    public class HomeDashboardViewModel : ObservableObject, IModuleMetadata
    {
        private readonly WindowsHealthService _windowsHealthService;
        private readonly DiskHealthService _diskHealthService;
        private int _healthScore = 95;
        private string _subtitle = "System is running optimally.";

        public HomeDashboardViewModel(WindowsHealthService windowsHealthService, DiskHealthService diskHealthService)
        {
            _windowsHealthService = windowsHealthService;
            _diskHealthService = diskHealthService;
            
            RefreshCommand = new RelayCommand(() => { });
            ExportCommand = new RelayCommand(() => { });
        }

        public string Id => "home";
        public string Title => "Home Dashboard";
        public string IconGlyph => "\uE80F";
        public string Category => "Dashboard";
        public string Description => "System health overview and quick actions.";
        public bool RequiresAdministrator => false;
        public int SortOrder => -100;
        public RiskLevel Risk => RiskLevel.Low;

        public int HealthScore
        {
            get => _healthScore;
            set => SetProperty(ref _healthScore, value);
        }

        public string Subtitle
        {
            get => _subtitle;
            set => SetProperty(ref _subtitle, value);
        }

        public ICommand RefreshCommand { get; }
        public ICommand ExportCommand { get; }

        // Placeholder properties for KPI tiles
        public string CpuUsage => "12%";
        public string RamUsage => "45%";
        public string DiskFree => "240 GB";
        public string PendingUpdates => "0";
    }
}
