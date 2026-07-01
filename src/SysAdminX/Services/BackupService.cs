using System.IO;
using System.IO.Compression;

namespace SysAdminX.Services;

public sealed class BackupService
{
    private readonly RollingFileLogger _logger;

    public BackupService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Copies a source folder into the destination, optionally as a timestamped
    /// ZIP archive. Reports progress and returns a summary.
    /// </summary>
    public async Task<BackupResult> RunBackupAsync(
        string sourceFolder,
        string destinationFolder,
        bool compress,
        IProgress<BackupProgress>? progress = null,
        CancellationToken ct = default)
    {
        var result = new BackupResult { StartedAt = DateTimeOffset.Now };

        if (string.IsNullOrWhiteSpace(sourceFolder) || !Directory.Exists(sourceFolder))
        {
            result.Success = false;
            result.Message = "Source folder does not exist.";
            return result;
        }
        if (string.IsNullOrWhiteSpace(destinationFolder))
        {
            result.Success = false;
            result.Message = "Destination folder is required.";
            return result;
        }

        try
        {
            Directory.CreateDirectory(destinationFolder);
            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var sourceName = new DirectoryInfo(sourceFolder).Name;

            if (compress)
            {
                var zipPath = Path.Combine(destinationFolder, $"{sourceName}_{stamp}.zip");
                _logger.Info($"Backup: compressing {sourceFolder} -> {zipPath}");
                progress?.Report(new BackupProgress { Message = $"Creating archive {Path.GetFileName(zipPath)}..." });

                await Task.Run(() =>
                {
                    if (File.Exists(zipPath)) File.Delete(zipPath);
                    ZipFile.CreateFromDirectory(sourceFolder, zipPath, CompressionLevel.Optimal, includeBaseDirectory: false);
                }, ct).ConfigureAwait(false);

                result.FilesCopied = 1;
                result.BytesCopied = new FileInfo(zipPath).Length;
                result.OutputPath = zipPath;
            }
            else
            {
                var targetRoot = Path.Combine(destinationFolder, $"{sourceName}_{stamp}");
                Directory.CreateDirectory(targetRoot);
                _logger.Info($"Backup: copying {sourceFolder} -> {targetRoot}");

                await Task.Run(() => CopyDirectory(sourceFolder, targetRoot, result, progress, ct), ct).ConfigureAwait(false);
                result.OutputPath = targetRoot;
            }

            result.Success = true;
            result.CompletedAt = DateTimeOffset.Now;
            result.Message = $"Backup complete. {result.FilesCopied} item(s), {DriveSizeText(result.BytesCopied)}.";
            _logger.Info($"Backup finished: {result.Message}");
        }
        catch (OperationCanceledException)
        {
            result.Success = false;
            result.Message = "Backup cancelled.";
            _logger.Warn("Backup cancelled by user.");
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Message = $"Backup failed: {ex.Message}";
            _logger.Error("Backup failed.", ex);
        }

        return result;
    }

    private static void CopyDirectory(
        string source,
        string target,
        BackupResult result,
        IProgress<BackupProgress>? progress,
        CancellationToken ct)
    {
        foreach (var dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            Directory.CreateDirectory(dir.Replace(source, target));
        }

        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            var destFile = file.Replace(source, target);
            try
            {
                File.Copy(file, destFile, overwrite: true);
                result.FilesCopied++;
                result.BytesCopied += new FileInfo(destFile).Length;
                if (result.FilesCopied % 25 == 0)
                    progress?.Report(new BackupProgress { Message = $"Copied {result.FilesCopied} file(s)...", FilesCopied = result.FilesCopied });
            }
            catch (Exception ex)
            {
                result.SkippedFiles++;
                progress?.Report(new BackupProgress { Message = $"Skipped {Path.GetFileName(file)}: {ex.Message}" });
            }
        }
    }

    private static string DriveSizeText(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return $"{value:0.##} {units[unit]}";
    }
}

public sealed class BackupProgress
{
    public string Message { get; set; } = string.Empty;
    public long FilesCopied { get; set; }
}

public sealed class BackupResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public long FilesCopied { get; set; }
    public long SkippedFiles { get; set; }
    public long BytesCopied { get; set; }
    public string OutputPath { get; set; } = string.Empty;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset CompletedAt { get; set; }
}
