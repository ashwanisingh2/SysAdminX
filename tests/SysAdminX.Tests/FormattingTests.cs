using SysAdminX.Models;
using Xunit;

namespace SysAdminX.Tests;

public sealed class FormattingTests
{
    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(1024L, "1 KB")]
    [InlineData(1024L * 1024L, "1 MB")]
    [InlineData(1024L * 1024L * 1024L, "1 GB")]
    public void FormatBytes_ReturnsExpectedUnits(long input, string expected)
    {
        Assert.Equal(expected, DriveHealthInfo.FormatBytes((ulong)input));
    }

    [Fact]
    public void DrivePercentages_AreCalculatedCorrectly()
    {
        var drive = new DriveHealthInfo { TotalBytes = 100, FreeBytes = 25 };
        Assert.Equal(75d, drive.UsedPercent, precision: 5);
        Assert.Equal(25d, drive.FreePercent, precision: 5);
    }
}
