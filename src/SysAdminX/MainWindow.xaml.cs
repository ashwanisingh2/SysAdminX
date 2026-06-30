using System.Windows;
using SysAdminX.Core;
using SysAdminX.Services;

namespace SysAdminX;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => WindowChromeService.Apply(this, AppServices.Current.ThemeService.IsDark);
        AppServices.Current.ThemeService.ThemeChanged += dark => Dispatcher.Invoke(() => WindowChromeService.Apply(this, dark));
    }
}
