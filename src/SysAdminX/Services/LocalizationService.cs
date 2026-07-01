using System.Globalization;
using System.Reflection;
using System.Resources;

namespace SysAdminX.Services
{
    public class LocalizationService : ILocalizationService
    {
        private ResourceManager _resourceManager;
        private CultureInfo _currentCulture;

        public LocalizationService()
        {
            _resourceManager = new ResourceManager("SysAdminX.Resources.Strings", Assembly.GetExecutingAssembly());
            _currentCulture = CultureInfo.CurrentUICulture;
        }

        public string GetString(string key)
        {
            return _resourceManager.GetString(key, _currentCulture) ?? key;
        }

        public string this[string key] => GetString(key);

        public void SetLanguage(string cultureCode)
        {
            _currentCulture = new CultureInfo(cultureCode);
            CultureInfo.CurrentUICulture = _currentCulture;
        }
    }
}
