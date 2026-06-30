using System.IO;

namespace SysAdminX.Services;

public sealed class RollingFileLogger
{
    private readonly object _syncRoot = new();
    private readonly string _logDirectory;
    private readonly string _logFilePath;
    private readonly long _maxBytes;
    private readonly int _maxRolls;

    public RollingFileLogger(string? baseDirectory = null, long maxBytes = 1_048_576, int maxRolls = 5)
    {
        baseDirectory ??= AppContext.BaseDirectory;
        _maxBytes = maxBytes;
        _maxRolls = maxRolls;

        var requestedDirectory = Path.Combine(baseDirectory, "Logs");
        _logDirectory = EnsureWritableDirectory(requestedDirectory, Path.Combine(Path.GetTempPath(), "SysAdminX", "Logs"));
        _logFilePath = Path.Combine(_logDirectory, "SysAdminX.log");
    }

    public string LogDirectory => _logDirectory;
    public string LogFilePath => _logFilePath;

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message, Exception? exception = null)
        => Write("ERROR", exception is null ? message : $"{message}{Environment.NewLine}{exception}");

    public void Write(string level, string message)
    {
        try
        {
            lock (_syncRoot)
            {
                Directory.CreateDirectory(_logDirectory);
                RollIfNeeded();
                File.AppendAllText(_logFilePath, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging must never crash the admin tool. If disk/USB logging fails, silently continue.
        }
    }

    private static string EnsureWritableDirectory(string preferred, string fallback)
    {
        try
        {
            Directory.CreateDirectory(preferred);
            var probe = Path.Combine(preferred, $".write-test-{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, "test");
            File.Delete(probe);
            return preferred;
        }
        catch
        {
            Directory.CreateDirectory(fallback);
            return fallback;
        }
    }

    private void RollIfNeeded()
    {
        var file = new FileInfo(_logFilePath);
        if (!file.Exists || file.Length < _maxBytes)
            return;

        for (var i = _maxRolls - 1; i >= 1; i--)
        {
            var source = $"{_logFilePath}.{i}";
            var dest = $"{_logFilePath}.{i + 1}";
            if (File.Exists(dest))
                File.Delete(dest);
            if (File.Exists(source))
                File.Move(source, dest);
        }

        var first = $"{_logFilePath}.1";
        if (File.Exists(first))
            File.Delete(first);

        File.Move(_logFilePath, first);
    }
}
