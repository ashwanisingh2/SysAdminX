using SysAdminX.Services;
using Xunit;

namespace SysAdminX.Tests;

public sealed class CsvExportTests
{
    private sealed class Sample
    {
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
        public string Notes { get; set; } = string.Empty;
    }

    [Fact]
    public void Export_WritesHeaderAndRows()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "SysAdminX.Tests", Guid.NewGuid().ToString("N"));
        try
        {
            var logger = new RollingFileLogger(tempRoot);
            var csv = new CsvExportService(logger, tempRoot);

            var items = new[]
            {
                new Sample { Name = "Alpha", Count = 1, Notes = "simple" },
                new Sample { Name = "Beta, Inc", Count = 2, Notes = "has \"quotes\"" }
            };

            var path = csv.Export(items, "SampleExport");

            Assert.NotNull(path);
            Assert.True(File.Exists(path));

            var text = File.ReadAllText(path!);
            Assert.Contains("Name,Count,Notes", text);
            Assert.Contains("Alpha,1,simple", text);
            // Comma and quote fields must be escaped/quoted.
            Assert.Contains("\"Beta, Inc\"", text);
            Assert.Contains("\"has \"\"quotes\"\"\"", text);
        }
        finally
        {
            try { Directory.Delete(tempRoot, recursive: true); } catch { }
        }
    }

    [Fact]
    public void Export_RespectsColumnSubset()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "SysAdminX.Tests", Guid.NewGuid().ToString("N"));
        try
        {
            var logger = new RollingFileLogger(tempRoot);
            var csv = new CsvExportService(logger, tempRoot);

            var items = new[] { new Sample { Name = "Alpha", Count = 1, Notes = "x" } };
            var path = csv.Export(items, "Subset", ["Name", "Count"]);

            var header = File.ReadLines(path!).First();
            Assert.Equal("Name,Count", header);
            Assert.DoesNotContain("Notes", header);
        }
        finally
        {
            try { Directory.Delete(tempRoot, recursive: true); } catch { }
        }
    }
}
