namespace SysAdminX.Models;

public sealed class ModuleDefinition
{
    public ModuleDefinition(string title, string iconGlyph, object viewModel, string description = "")
    {
        Title = title;
        IconGlyph = iconGlyph;
        ViewModel = viewModel;
        Description = description;
    }

    public string Title { get; }
    public string IconGlyph { get; }
    public string Description { get; }
    public object ViewModel { get; }
}
