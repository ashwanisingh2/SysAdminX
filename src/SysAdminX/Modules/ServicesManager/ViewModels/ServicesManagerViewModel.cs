using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.ServiceProcess;
using System.Threading.Tasks;
using System.Windows.Input;
using SysAdminX.Core;

namespace SysAdminX.Modules.ServicesManager.ViewModels
{
    public class ServiceItemViewModel : ObservableObject
    {
        private readonly ServiceController _controller;
        private string _status = string.Empty;

        public ServiceItemViewModel(ServiceController controller)
        {
            _controller = controller;
            ServiceName = controller.ServiceName;
            DisplayName = controller.DisplayName;
            _status = controller.Status.ToString();
        }

        public string ServiceName { get; }
        public string DisplayName { get; }
        
        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        public void RefreshStatus()
        {
            _controller.Refresh();
            Status = _controller.Status.ToString();
        }

        public async Task StartAsync()
        {
            if (_controller.Status == ServiceControllerStatus.Stopped)
            {
                _controller.Start();
                await Task.Run(() => _controller.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(10)));
                RefreshStatus();
            }
        }

        public async Task StopAsync()
        {
            if (_controller.Status == ServiceControllerStatus.Running && _controller.CanStop)
            {
                _controller.Stop();
                await Task.Run(() => _controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10)));
                RefreshStatus();
            }
        }
    }

    public class ServicesManagerViewModel : ObservableObject, IModuleMetadata
    {
        private string _searchQuery = "";
        private ObservableCollection<ServiceItemViewModel> _allServices = new();
        private ObservableCollection<ServiceItemViewModel> _filteredServices = new();
        private ServiceItemViewModel? _selectedService;

        public ServicesManagerViewModel()
        {
            RefreshCommand = new RelayCommand(LoadServices);
            StartServiceCommand = new RelayCommand(async () => { if (SelectedService != null) await SelectedService.StartAsync(); }, () => SelectedService?.Status == "Stopped");
            StopServiceCommand = new RelayCommand(async () => { if (SelectedService != null) await SelectedService.StopAsync(); }, () => SelectedService?.Status == "Running");

            Task.Run(() => LoadServices());
        }

        public string Id => "services";
        public string Title => "Services Manager";
        public string IconGlyph => "\uEA07";
        public string Category => "Management";
        public string Description => "Manage Windows Services.";
        public bool RequiresAdministrator => true;
        public int SortOrder => 10;
        public RiskLevel Risk => RiskLevel.Medium;

        public string SearchQuery
        {
            get => _searchQuery;
            set
            {
                if (SetProperty(ref _searchQuery, value))
                {
                    FilterServices();
                }
            }
        }

        public ObservableCollection<ServiceItemViewModel> Services
        {
            get => _filteredServices;
            set => SetProperty(ref _filteredServices, value);
        }

        public ServiceItemViewModel? SelectedService
        {
            get => _selectedService;
            set
            {
                if (SetProperty(ref _selectedService, value))
                {
                    ((RelayCommand)StartServiceCommand).RaiseCanExecuteChanged();
                    ((RelayCommand)StopServiceCommand).RaiseCanExecuteChanged();
                }
            }
        }

        public ICommand RefreshCommand { get; }
        public ICommand StartServiceCommand { get; }
        public ICommand StopServiceCommand { get; }

        private void LoadServices()
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                _allServices.Clear();
                var services = ServiceController.GetServices().OrderBy(s => s.DisplayName);
                foreach (var s in services)
                {
                    _allServices.Add(new ServiceItemViewModel(s));
                }
                FilterServices();
            });
        }

        private void FilterServices()
        {
            if (string.IsNullOrWhiteSpace(SearchQuery))
            {
                Services = new ObservableCollection<ServiceItemViewModel>(_allServices);
            }
            else
            {
                var lowerQuery = SearchQuery.ToLower();
                Services = new ObservableCollection<ServiceItemViewModel>(
                    _allServices.Where(s => s.DisplayName.ToLower().Contains(lowerQuery) || s.ServiceName.ToLower().Contains(lowerQuery))
                );
            }
        }
    }
}
