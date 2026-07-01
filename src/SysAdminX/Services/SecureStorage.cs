using System.Security.Cryptography;
using System.Text;

namespace SysAdminX.Services;

/// <summary>
/// Encrypts small secrets (like API keys) using Windows DPAPI scoped to the
/// current user. The protected value can only be decrypted by the same
/// Windows user on the same machine, so keys are never stored in plain text.
/// </summary>
public static class SecureStorage
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("SysAdminX.SecureStorage.v1");

    public static string? Protect(string? plainText)
    {
        if (string.IsNullOrEmpty(plainText))
            return null;
        try
        {
            var data = Encoding.UTF8.GetBytes(plainText);
            var encrypted = ProtectedData.Protect(data, Entropy, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(encrypted);
        }
        catch
        {
            return null;
        }
    }

    public static string? Unprotect(string? protectedBase64)
    {
        if (string.IsNullOrEmpty(protectedBase64))
            return null;
        try
        {
            var encrypted = Convert.FromBase64String(protectedBase64);
            var data = ProtectedData.Unprotect(encrypted, Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(data);
        }
        catch
        {
            return null;
        }
    }
}
