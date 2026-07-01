using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;

namespace SysAdminX.Services;

/// <summary>
/// Exports any collection of objects to a CSV file using their public
/// readable properties as columns. Used by module tables (Software, Winget,
/// Security, Network) so admins can save inventories and reports.
/// </summary>
public sealed class CsvExportService
{
    private readonly RollingFileLogger _logger;
    private readonly string _exportsDirectory;

    public CsvExportService(RollingFileLogger logger, string? baseDirectory = null)
    {
        _logger = logger;
        baseDirectory ??= AppContext.BaseDirectory;
        _exportsDirectory = EnsureWritable(
            Path.Combine(baseDirectory, "Exports"),
            Path.Combine(Path.GetTempPath(), "SysAdminX", "Exports"));
    }

    public string ExportsDirectory => _exportsDirectory;

    /// <summary>Writes items to a timestamped CSV and returns the file path (or null on failure).</summary>
    public string? Export<T>(IEnumerable<T> items, string baseName, IReadOnlyList<string>? columns = null)
    {
        try
        {
            var list = items.ToList();
            Directory.CreateDirectory(_exportsDirectory);
            var fileName = $"{Sanitize(baseName)}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            var path = Path.Combine(_exportsDirectory, fileName);

            var props = typeof(T)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && IsSimple(p.PropertyType))
                .ToList();

            if (columns is { Count: > 0 })
                props = props.Where(p => columns.Contains(p.Name)).ToList();

            var sb = new StringBuilder();
            sb.AppendLine(string.Join(",", props.Select(p => Escape(p.Name))));

            foreach (var item in list)
            {
                var cells = props.Select(p =>
                {
                    object? value = null;
                    try { value = p.GetValue(item); } catch { /* ignore */ }
                    return Escape(value?.ToString() ?? string.Empty);
                });
                sb.AppendLine(string.Join(",", cells));
            }

            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            _logger.Info($"CSV export written: {path} ({list.Count} row(s)).");
            return path;
        }
        catch (Exception ex)
        {
            _logger.Error($"CSV export failed for '{baseName}'.", ex);
            return null;
        }
    }

    public void OpenExportsFolder()
    {
        try
        {
            Directory.CreateDirectory(_exportsDirectory);
            Process.Start(new ProcessStartInfo(_exportsDirectory) { UseShellExecute = true });
        }
        catch (Exception ex) { _logger.Error("Could not open Exports folder.", ex); }
    }

    public void OpenFile(string path)
    {
        try
        {
            if (File.Exists(path))
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex) { _logger.Error($"Could not open export file {path}.", ex); }
    }

    private static bool IsSimple(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal)
               || t == typeof(DateTime) || t == typeof(DateTimeOffset) || t == typeof(TimeSpan)
               || t == typeof(Guid);
    }

    private static string Escape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }

    private static string Sanitize(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name.Replace(' ', '_');
    }

    private static string EnsureWritable(string preferred, string fallback)
    {
        try
        {
            Directory.CreateDirectory(preferred);
            var probe = Path.Combine(preferred, $".probe-{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return preferred;
        }
        catch
        {
            Directory.CreateDirectory(fallback);
            return fallback;
        }
    }
}
