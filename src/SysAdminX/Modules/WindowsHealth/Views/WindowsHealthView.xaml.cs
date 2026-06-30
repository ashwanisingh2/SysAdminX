using System.Windows;
using System.Windows.Controls;
using SysAdminX.Modules.WindowsHealth.ViewModels;

namespace SysAdminX.Modules.WindowsHealth.Views;

public partial class WindowsHealthView : UserControl
{
    public WindowsHealthView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is WindowsHealthViewModel viewModel)
            viewModel.StartLiveRefresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is WindowsHealthViewModel viewModel)
            viewModel.StopLiveRefresh();
    }
}
