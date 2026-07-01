using System.Windows;
using System.Windows.Controls;
using SysAdminX.Modules.RegistryTools.ViewModels;

namespace SysAdminX.Modules.RegistryTools.Views
{
    public partial class RegistryToolsView : UserControl
    {
        public RegistryToolsView()
        {
            InitializeComponent();
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (DataContext is RegistryToolsViewModel viewModel && e.NewValue is RegistryKeyNode node)
            {
                viewModel.SelectedNode = node;
            }
        }
    }
}
