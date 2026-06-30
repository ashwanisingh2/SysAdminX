using System.IO;

namespace SysAdminX.Models;

public sealed class ReportFileInfo
{
    public string FileName { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime CreatedLocal { get; set; }
    public DateTime ModifiedLocal { get; set; }

    public string Type => Extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase) ? "PDF" : "HTML";
    public string SizeDisplay => FormatBytes((ulong)Math.Max(0, SizeBytes));
    public string CreatedDisplay => CreatedLocal.ToString("yyyy-MM-dd HH:mm:ss");

    public static ReportFileInfo FromFile(string path)
    {
        var info = new FileInfo(path);
        return new ReportFileInfo
        {
            FileName = info.Name,
            FullPath = info.FullName,
            Extension = info.Extension,
            SizeBytes = info.Length,
            CreatedLocal = info.CreationTime,
            ModifiedLocal = info.LastWriteTime
        };
    }

    private static string FormatBytes(ulong bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return $"{value:0.##} {units[unit]}";
    }
}
