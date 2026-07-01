using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SysAdminX.Core;

namespace SysAdminX.Services
{
    public class CredentialVault : ICredentialVault
    {
        private readonly string _vaultPath;

        public CredentialVault()
        {
            var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SysAdminX", "Vault");
            Directory.CreateDirectory(appData);
            _vaultPath = appData;
        }

        public void SaveSecret(string key, string value)
        {
            var data = Encoding.UTF8.GetBytes(value);
            var encrypted = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
            var file = Path.Combine(_vaultPath, $"{key}.dat");
            File.WriteAllBytes(file, encrypted);
        }

        public string? LoadSecret(string key)
        {
            var file = Path.Combine(_vaultPath, $"{key}.dat");
            if (!File.Exists(file)) return null;

            try
            {
                var encrypted = File.ReadAllBytes(file);
                var decrypted = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(decrypted);
            }
            catch
            {
                return null;
            }
        }
    }
}
