namespace SysAdminX.Services
{
    public interface ICredentialVault
    {
        void SaveSecret(string key, string value);
        string? LoadSecret(string key);
    }
}
