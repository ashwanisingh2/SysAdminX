using SysAdminX.Services;
using Xunit;

namespace SysAdminX.Tests;

public sealed class WingetOutputParserTests
{
    [Fact]
    public void Parse_InstalledTable_ReturnsPackages()
    {
        // Simulated `winget list` output including spinner noise and a separator row.
        var output = string.Join('\n',
            "   -",
            "   \\",
            "Name                 Id                     Version      Source",
            "-----------------------------------------------------------------",
            "Git                  Git.Git                2.54.0       winget",
            "Google Chrome        Google.Chrome          120.0.1       winget",
            "Some Local App       LocalPublisher.App     1.2.3");

        var packages = WingetOutputParser.Parse(output);

        Assert.Equal(3, packages.Count);
        Assert.Contains(packages, p => p.Id == "Git.Git" && p.InstalledVersion == "2.54.0" && p.Source == "winget");
        Assert.Contains(packages, p => p.Name == "Google Chrome" && p.Id == "Google.Chrome");
        Assert.Contains(packages, p => p.Id == "LocalPublisher.App" && p.Source == "");
    }

    [Fact]
    public void Parse_UpgradeTable_CapturesAvailableColumn()
    {
        var output = string.Join('\n',
            "Name             Id                  Version    Available   Source",
            "------------------------------------------------------------------",
            "Microsoft Edge   Microsoft.Edge      120.0      121.0       winget",
            "2 upgrades available.");

        var packages = WingetOutputParser.Parse(output);

        Assert.Single(packages);
        var edge = packages[0];
        Assert.Equal("Microsoft.Edge", edge.Id);
        Assert.Equal("120.0", edge.InstalledVersion);
        Assert.Equal("121.0", edge.AvailableVersion);
        Assert.True(edge.HasUpdate);
    }

    [Fact]
    public void Parse_EmptyOrGarbage_ReturnsEmpty()
    {
        Assert.Empty(WingetOutputParser.Parse(""));
        Assert.Empty(WingetOutputParser.Parse("   \n  -  \n  \\  \n"));
        Assert.Empty(WingetOutputParser.Parse("random text with no table"));
    }

    [Fact]
    public void CleanLines_StripsSpinnerAndCarriageReturns()
    {
        var raw = "progress\rfinal line\n   |   \n   -   \nreal content";
        var lines = WingetOutputParser.CleanLines(raw);

        Assert.Contains("final line", lines);
        Assert.Contains("real content", lines);
        Assert.DoesNotContain(lines, l => l.Trim() is "|" or "-");
    }

    [Fact]
    public void Parse_TrailerLines_AreIgnored()
    {
        var output = string.Join('\n',
            "Name        Id           Version",
            "--------------------------------",
            "App One     Pub.AppOne   1.0",
            "No installed package found matching input criteria.");

        var packages = WingetOutputParser.Parse(output);

        Assert.Single(packages);
        Assert.Equal("Pub.AppOne", packages[0].Id);
    }
}
