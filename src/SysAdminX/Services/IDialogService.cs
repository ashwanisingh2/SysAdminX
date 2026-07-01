using System.Threading.Tasks;

namespace SysAdminX.Services
{
    public interface IDialogService
    {
        Task<bool> ShowConfirmAsync(string title, string message);
        Task<string?> ShowInputAsync(string title, string message, string defaultValue = "");
        Task<string?> ShowFilePickerAsync(string filter = "All files (*.*)|*.*");
        Task ShowMessageAsync(string title, string message);
    }
}
