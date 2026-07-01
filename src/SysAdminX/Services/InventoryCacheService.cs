using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;

namespace SysAdminX.Services
{
    public class InventoryCacheService : IInventoryCache
    {
        private readonly string _dbPath;

        public InventoryCacheService()
        {
            var dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
            Directory.CreateDirectory(dataDir);
            _dbPath = Path.Combine(dataDir, "sysadminx.db");
        }

        public async Task InitializeAsync()
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = @"
                CREATE TABLE IF NOT EXISTS Snapshots (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Category TEXT NOT NULL,
                    Data TEXT NOT NULL,
                    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
                );
            ";
            await command.ExecuteNonQueryAsync();
        }

        public async Task SaveSnapshotAsync(string category, string jsonData)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO Snapshots (Category, Data) VALUES ($category, $data);
            ";
            command.Parameters.AddWithValue("$category", category);
            command.Parameters.AddWithValue("$data", jsonData);
            await command.ExecuteNonQueryAsync();
        }

        public async Task<string?> GetLatestSnapshotAsync(string category)
        {
            using var connection = new SqliteConnection($"Data Source={_dbPath}");
            await connection.OpenAsync();

            var command = connection.CreateCommand();
            command.CommandText = @"
                SELECT Data FROM Snapshots WHERE Category = $category ORDER BY CreatedAt DESC LIMIT 1;
            ";
            command.Parameters.AddWithValue("$category", category);
            
            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return reader.GetString(0);
            }
            return null;
        }
    }
}
