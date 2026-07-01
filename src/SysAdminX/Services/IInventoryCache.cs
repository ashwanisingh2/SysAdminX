using System.Threading.Tasks;

namespace SysAdminX.Services
{
    public interface IInventoryCache
    {
        Task InitializeAsync();
        Task SaveSnapshotAsync(string category, string jsonData);
        Task<string?> GetLatestSnapshotAsync(string category);
    }
}
