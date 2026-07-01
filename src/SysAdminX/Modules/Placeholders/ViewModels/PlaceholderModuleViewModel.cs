using SysAdminX.Core;
using SysAdminX.Core;

namespace SysAdminX.Modules.Placeholders.ViewModels;

public class PlaceholderModuleViewModel : ObservableObject, IModuleMetadata
{
    public PlaceholderModuleViewModel(string title, string description)
    {
        Title = title;
        Description = description;
    }

    public string Title { get; }
    public string Description { get; }

    public string Id => "PlaceholderModule";
    
    public string IconGlyph => "\uE9D9";
    public string Category => "Management";
    
    public bool RequiresAdministrator => false;
    public int SortOrder => 10;
    public RiskLevel Risk => RiskLevel.Low;
}
