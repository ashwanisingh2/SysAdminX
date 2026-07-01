using System.Windows;
using System.Windows.Controls;
using SysAdminX.Modules.Monitoring.ViewModels;

namespace SysAdminX.Modules.Monitoring.Views;

public partial class MonitoringView : UserControl
{
    public MonitoringView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MonitoringViewModel vm)
            vm.Start();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MonitoringViewModel vm)
            vm.Stop();
    }
}
