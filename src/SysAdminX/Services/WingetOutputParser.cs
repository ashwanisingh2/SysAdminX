using System.Text.RegularExpressions;

namespace SysAdminX.Services;

/// <summary>
/// Parses winget's human-readable table output into structured packages.
/// Kept separate from WingetService so the fragile text parsing is unit-testable.
/// </summary>
public static class WingetOutputParser
{
    public static List<WingetPackage> Parse(string output)
    {
        var packages = new List<WingetPackage>();
        if (string.IsNullOrWhiteSpace(output))
            return packages;

        var lines = CleanLines(output);

        int headerIdx = lines.FindIndex(l =>
            Regex.IsMatch(l, @"\bName\b") && Regex.IsMatch(l, @"\bId\b"));
        if (headerIdx < 0)
            return packages;

        var header = lines[headerIdx];

        int nameStart = IndexOfColumn(header, "Name");
        int idStart = IndexOfColumn(header, "Id");
        int versionStart = IndexOfColumn(header, "Version");
        int availableStart = IndexOfColumn(header, "Available");
        int sourceStart = IndexOfColumn(header, "Source");

        if (nameStart < 0 || idStart < 0)
            return packages;

        var boundaries = new List<(string Key, int Start)>
        {
            ("Name", nameStart),
            ("Id", idStart),
        };
        if (versionStart >= 0) boundaries.Add(("Version", versionStart));
        if (availableStart >= 0) boundaries.Add(("Available", availableStart));
        if (sourceStart >= 0) boundaries.Add(("Source", sourceStart));
        boundaries = boundaries.OrderBy(b => b.Start).ToList();

        for (var i = headerIdx + 1; i < lines.Count; i++)
        {
            var line = lines[i];
            if (IsSeparator(line) || IsTrailer(line))
                continue;

            var fields = SliceByBoundaries(line, boundaries);
            var pkg = new WingetPackage
            {
                Name = Get(fields, "Name"),
                Id = Get(fields, "Id"),
                InstalledVersion = Get(fields, "Version"),
                AvailableVersion = Get(fields, "Available"),
                Source = Get(fields, "Source")
            };

            if (!string.IsNullOrWhiteSpace(pkg.Id) || !string.IsNullOrWhiteSpace(pkg.Name))
                packages.Add(pkg);
        }

        return packages;
    }

    public static List<string> CleanLines(string output)
    {
        var cleaned = new List<string>();
        foreach (var rawLine in output.Split('\n'))
        {
            var segment = rawLine;
            var lastCr = segment.LastIndexOf('\r');
            if (lastCr >= 0)
                segment = segment[(lastCr + 1)..];

            segment = new string(segment.Where(c => c >= ' ' || c == '\t').ToArray()).TrimEnd();

            if (string.IsNullOrWhiteSpace(segment))
                continue;
            if (IsProgressNoise(segment))
                continue;

            cleaned.Add(segment);
        }
        return cleaned;
    }

    private static bool IsProgressNoise(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.Length == 0) return true;
        return trimmed.All(c =>
            c is '-' or '\\' or '|' or '/' or '.' or '%' or ' '
            or '\u2588' or '\u2591' or '\u2592' or '\u2593' or '\u2580' or '\u2584'
            or '█' or '▒' or '░' or 'K' or 'M' or 'B');
    }

    private static Dictionary<string, string> SliceByBoundaries(string line, List<(string Key, int Start)> boundaries)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < boundaries.Count; i++)
        {
            var start = boundaries[i].Start;
            var end = i + 1 < boundaries.Count ? boundaries[i + 1].Start : line.Length;

            if (start >= line.Length) { result[boundaries[i].Key] = string.Empty; continue; }
            end = Math.Min(end, line.Length);
            if (end < start) end = start;
            result[boundaries[i].Key] = line[start..end].Trim();
        }
        return result;
    }

    private static string Get(Dictionary<string, string> fields, string key)
        => fields.TryGetValue(key, out var v) ? v : string.Empty;

    private static int IndexOfColumn(string header, string column)
    {
        var match = Regex.Match(header, $@"\b{Regex.Escape(column)}\b");
        return match.Success ? match.Index : -1;
    }

    private static bool IsSeparator(string line)
    {
        var t = line.Trim();
        return t.Length > 0 && t.All(c => c is '-' or '\u2500' or '\u2015' or '=' or ' ');
    }

    private static bool IsTrailer(string line)
    {
        return Regex.IsMatch(line, @"upgrade[s]? available", RegexOptions.IgnoreCase)
            || Regex.IsMatch(line, @"^\s*\d+\s+package", RegexOptions.IgnoreCase)
            || line.StartsWith("The following", StringComparison.OrdinalIgnoreCase)
            || line.StartsWith("No ", StringComparison.OrdinalIgnoreCase);
    }
}
