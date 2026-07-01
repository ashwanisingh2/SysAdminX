using System.Windows;
using System.Windows.Controls;
using SysAdminX.Modules.ProcessMonitor.ViewModels;

namespace SysAdminX.Modules.ProcessMonitor.Views;

public partial class ProcessMonitorView : UserControl
{
    public ProcessMonitorView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is ProcessMonitorViewModel vm) vm.Start();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is ProcessMonitorViewModel vm) vm.Stop();
    }
}
