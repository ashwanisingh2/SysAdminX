namespace SysAdminX.Services
{
    public interface ILocalizationService
    {
        string GetString(string key);
        string this[string key] { get; }
        void SetLanguage(string cultureCode);
    }
}
