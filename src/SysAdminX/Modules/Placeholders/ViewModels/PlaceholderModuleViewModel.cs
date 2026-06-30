using SysAdminX.Core;

namespace SysAdminX.Modules.Placeholders.ViewModels;

public class PlaceholderModuleViewModel : ObservableObject
{
    public PlaceholderModuleViewModel(string title, string description)
    {
        Title = title;
        Description = description;
    }

    public string Title { get; }
    public string Description { get; }
}
