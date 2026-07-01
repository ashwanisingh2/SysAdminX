using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace SysAdminX.Services
{
    public class DialogService : IDialogService
    {
        public Task<bool> ShowConfirmAsync(string title, string message)
        {
            var result = MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
            return Task.FromResult(result == MessageBoxResult.Yes);
        }

        public Task<string?> ShowInputAsync(string title, string message, string defaultValue = "")
        {
            // For now, return defaultValue (since WPF lacks a built-in input dialog, a custom window is needed)
            // Phase 2: Create CustomInputDialog
            return Task.FromResult<string?>(defaultValue);
        }

        public Task<string?> ShowFilePickerAsync(string filter = "All files (*.*)|*.*")
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = filter
            };

            if (openFileDialog.ShowDialog() == true)
            {
                return Task.FromResult<string?>(openFileDialog.FileName);
            }

            return Task.FromResult<string?>(null);
        }

        public Task ShowMessageAsync(string title, string message)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
            return Task.CompletedTask;
        }
    }
}
