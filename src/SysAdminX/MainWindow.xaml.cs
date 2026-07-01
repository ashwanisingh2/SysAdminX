using System;
using System.Windows;
using System.Windows.Input;

namespace SysAdminX;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        
        // Command Palette toggle (Ctrl+K)
        this.PreviewKeyDown += MainWindow_PreviewKeyDown;
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (CommandPaletteOverlay.Visibility == Visibility.Visible)
            {
                CommandPaletteOverlay.Visibility = Visibility.Collapsed;
            }
            else
            {
                CommandPaletteOverlay.Visibility = Visibility.Visible;
                CommandPaletteSearchBox.Focus();
                CommandPaletteSearchBox.SelectAll();
            }
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && CommandPaletteOverlay.Visibility == Visibility.Visible)
        {
            CommandPaletteOverlay.Visibility = Visibility.Collapsed;
            e.Handled = true;
        }
    }
}
