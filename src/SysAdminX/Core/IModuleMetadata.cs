namespace SysAdminX.Core
{
    public interface IModuleMetadata
    {
        string Id { get; }
        string Title { get; }
        string IconGlyph { get; }
        string Category { get; }
        string Description { get; }
        bool RequiresAdministrator { get; }
        int SortOrder { get; }
        RiskLevel Risk { get; }
    }
}
