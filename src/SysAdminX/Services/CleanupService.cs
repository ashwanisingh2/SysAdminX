using System.IO;
using System.Runtime.InteropServices;

namespace SysAdminX.Services;

/// <summary>
/// Scans for reclaimable disk space (temp files, browser caches, Recycle Bin,
/// Windows Update cache, thumbnails) and cleans selected categories.
/// SAFETY: scanning is read-only; cleaning only ever touches files inside the
/// known cache/temp folders, skips files in use, and never deletes system files.
/// The caller must pass an explicit confirmation flag to clean.
/// </summary>
public sealed class CleanupService
{
    private readonly RollingFileLogger _logger;

    public CleanupService(RollingFileLogger logger)
    {
        _logger = logger;
    }

    public Task<List<CleanupCategory>> ScanAsync(CancellationToken ct = default)
        => Task.Run(() => Scan(ct), ct);

    private List<CleanupCategory> Scan(CancellationToken ct)
    {
        _logger.Info("Cleanup: scan started.");
        var categories = new List<CleanupCategory>();

        categories.Add(BuildDirCategory("Temporary files",
            "Windows and user temp folders.",
            [Path.GetTempPath(), Environment.GetEnvironmentVariable("SystemRoot") is { } win ? Path.Combine(win, "Temp") : null],
            ct));

        categories.Add(BuildDirCategory("Browser caches",
            "Chrome, Edge, and Firefox cache folders.",
            GetBrowserCacheDirs(),
            ct));

        categories.Add(BuildDirCategory("Windows Update cache",
            "Downloaded update files (SoftwareDistribution). May require admin.",
            [Environment.GetEnvironmentVariable("SystemRoot") is { } w ? Path.Combine(w, "SoftwareDistribution", "Download") : null],
            ct));

        categories.Add(BuildDirCategory("Thumbnail cache",
            "Explorer thumbnail cache files.",
            [Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "Windows", "Explorer")],
            ct, filePattern: "thumbcache_*.db"));

        categories.Add(BuildRecycleBinCategory());

        _logger.Info($"Cleanup: scan complete. {categories.Sum(c => c.FileCount)} item(s), {FormatBytes(categories.Sum(c => c.TotalBytes))} reclaimable.");
        return categories;
    }

    // ── Directory-based categories ────────────────────────────────────────────

    private CleanupCategory BuildDirCategory(string name, string description, IEnumerable<string?> dirs, CancellationToken ct, string filePattern = "*")
    {
        var category = new CleanupCategory { Name = name, Description = description, Kind = CleanupKind.Directory, FilePattern = filePattern };
        foreach (var dir in dirs)
        {
            if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                continue;
            category.Paths.Add(dir);
            try
            {
                foreach (var file in EnumerateFilesSafe(dir, filePattern))
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        var info = new FileInfo(file);
                        category.TotalBytes += info.Length;
                        category.FileCount++;
                    }
                    catch { /* skip unreadable */ }
                }
            }
            catch (Exception ex)
            {
                _logger.Warn($"Cleanup: could not scan {dir}: {ex.Message}");
            }
        }
        return category;
    }

    private static IEnumerable<string> GetBrowserCacheDirs()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        yield return Path.Combine(local, "Google", "Chrome", "User Data", "Default", "Cache");
        yield return Path.Combine(local, "Microsoft", "Edge", "User Data", "Default", "Cache");

        var ffProfiles = Path.Combine(local, "Mozilla", "Firefox", "Profiles");
        if (Directory.Exists(ffProfiles))
            foreach (var profile in Directory.GetDirectories(ffProfiles))
                yield return Path.Combine(profile, "cache2");
    }

    private static IEnumerable<string> EnumerateFilesSafe(string root, string pattern)
    {
        // Manual recursive walk that skips folders we can't access.
        var stack = new Stack<string>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var dir = stack.Pop();
            string[] files;
            try { files = Directory.GetFiles(dir, pattern); }
            catch { continue; }
            foreach (var f in files) yield return f;

            string[] subs;
            try { subs = Directory.GetDirectories(dir); }
            catch { continue; }
            foreach (var s in subs) stack.Push(s);
        }
    }

    // ── Recycle Bin (via shell APIs) ──────────────────────────────────────────

    private CleanupCategory BuildRecycleBinCategory()
    {
        var category = new CleanupCategory
        {
            Name = "Recycle Bin",
            Description = "Files in the Recycle Bin across all drives.",
            Kind = CleanupKind.RecycleBin
        };
        try
        {
            var info = new SHQUERYRBINFO { cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)) };
            if (SHQueryRecycleBin(null, ref info) == 0)
            {
                category.TotalBytes = info.i64Size;
                category.FileCount = (long)info.i64NumItems;
            }
        }
        catch (Exception ex)
        {
            _logger.Warn($"Cleanup: could not query Recycle Bin: {ex.Message}");
        }
        return category;
    }

    // ── Cleaning (requires explicit confirmation) ─────────────────────────────

    public Task<CleanupResult> CleanAsync(IEnumerable<CleanupCategory> categories, bool confirmed, IProgress<string>? progress = null, CancellationToken ct = default)
        => Task.Run(() => Clean(categories.ToList(), confirmed, progress, ct), ct);

    private CleanupResult Clean(List<CleanupCategory> categories, bool confirmed, IProgress<string>? progress, CancellationToken ct)
    {
        var result = new CleanupResult();
        if (!confirmed)
        {
            result.Message = "Cleanup was not confirmed. Nothing was deleted.";
            return result;
        }

        _logger.Info($"Cleanup: cleaning {categories.Count} selected category(ies).");
        foreach (var category in categories)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report($"Cleaning {category.Name}...");

            if (category.Kind == CleanupKind.RecycleBin)
            {
                try
                {
                    const uint noConfirm = 0x1, noProgress = 0x2, noSound = 0x4;
                    SHEmptyRecycleBin(IntPtr.Zero, null, noConfirm | noProgress | noSound);
                    result.FreedBytes += category.TotalBytes;
                    result.FilesDeleted += category.FileCount;
                    _logger.Info("Cleanup: emptied Recycle Bin.");
                }
                catch (Exception ex)
                {
                    _logger.Warn($"Cleanup: Recycle Bin empty failed: {ex.Message}");
                }
                continue;
            }

            foreach (var dir in category.Paths)
            {
                if (!IsSafeToClean(dir))
                {
                    _logger.Warn($"Cleanup: refusing to clean protected path {dir}.");
                    continue;
                }
                foreach (var file in EnumerateFilesSafe(dir, category.FilePattern))
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        var info = new FileInfo(file);
                        var size = info.Length;
                        info.Delete();
                        result.FreedBytes += size;
                        result.FilesDeleted++;
                    }
                    catch
                    {
                        result.Skipped++; // in use, locked, or protected
                    }
                }
            }
        }

        result.Success = true;
        result.Message = $"Freed {FormatBytes(result.FreedBytes)} — {result.FilesDeleted} file(s) removed, {result.Skipped} skipped (in use/locked).";
        _logger.Info($"Cleanup: {result.Message}");
        return result;
    }

    /// <summary>Guard: only allow cleaning inside known temp/cache trees, never system roots.</summary>
    private static bool IsSafeToClean(string dir)
    {
        var full = Path.GetFullPath(dir).TrimEnd('\\').ToLowerInvariant();
        var win = (Environment.GetEnvironmentVariable("SystemRoot") ?? @"C:\Windows").ToLowerInvariant();

        // Explicitly protected roots.
        string[] forbidden =
        [
            win, $"{win}\\system32", @"c:\", @"c:\program files", @"c:\program files (x86)",
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).ToLowerInvariant()
        ];
        if (forbidden.Contains(full))
            return false;

        // Must contain a temp/cache marker to be eligible.
        return full.Contains("temp") || full.Contains("cache") || full.Contains("softwaredistribution")
               || full.Contains("explorer");
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes; var unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return $"{value:0.##} {units[unit]}";
    }

    // ── P/Invoke ──────────────────────────────────────────────────────────────

    [StructLayout(LayoutKind.Sequential, Pack = 0)]
    private struct SHQUERYRBINFO
    {
        public int cbSize;
        public long i64Size;
        public long i64NumItems;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBin(string? pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? pszRootPath, uint dwFlags);
}

// ── Models ───────────────────────────────────────────────────────────────────

public enum CleanupKind { Directory, RecycleBin }

public sealed class CleanupCategory
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public CleanupKind Kind { get; set; }
    public List<string> Paths { get; set; } = [];
    public string FilePattern { get; set; } = "*";
    public long TotalBytes { get; set; }
    public long FileCount { get; set; }
    public bool IsSelected { get; set; } = true;

    public string SizeDisplay
    {
        get
        {
            string[] units = ["B", "KB", "MB", "GB", "TB"];
            double value = TotalBytes; var unit = 0;
            while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
            return $"{value:0.##} {units[unit]}";
        }
    }
}

public sealed class CleanupResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public long FreedBytes { get; set; }
    public long FilesDeleted { get; set; }
    public long Skipped { get; set; }
}
