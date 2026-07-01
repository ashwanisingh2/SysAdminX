using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SysAdminX.Core
{
    public class PreviewResult
    {
        public bool IsDangerous { get; set; }
        public string WarningText { get; set; } = string.Empty;
        public long SizeImpactBytes { get; set; }
        public List<string> ImpactedItems { get; set; } = new();
    }

    public class BackupToken
    {
        public string Id { get; set; } = string.Empty;
        public string BackupPath { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // "Registry", "File", "RestorePoint"
    }

    public class CommandResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
    }

    public interface IAdminCommand
    {
        string DisplayName { get; }
        RiskLevel Risk { get; }
        Task<PreviewResult> PreviewAsync(CancellationToken ct);
        Task<BackupToken> CreateBackupAsync(CancellationToken ct);
        Task<CommandResult> ExecuteAsync(CancellationToken ct);
        Task<CommandResult> RollbackAsync(BackupToken token, CancellationToken ct);
    }
}
