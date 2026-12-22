using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class ExcludedPathNormalizeTests
{
    [Theory]
    [InlineData(@"""C:\Users\Student\Downloads""", @"C:\Users\Student\Downloads")]
    [InlineData(@"  ""C:\Temp""  ", @"C:\Temp")]
    [InlineData(@"""  C:\Temp\  """, @"C:\Temp")]
    [InlineData(@"""C:\""", @"C:\")]
    [InlineData(@"""C:/""", @"C:\")]
    [InlineData(@"""C:\\""", @"C:\")]
    public void NormalizePathForExclusion_StripsOuterQuotesAndNormalizes(string input, string expected)
    {
        Assert.Equal(expected, ExplorerMonitorService.NormalizePathForExclusion(input));
    }

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    [InlineData("  \"\"  ")]
    public void NormalizePathForExclusion_QuotedBlankEntries_ReturnEmpty(string input)
    {
        Assert.Equal(string.Empty, ExplorerMonitorService.NormalizePathForExclusion(input));
    }

    [Fact]
    public void ParseExcludedPaths_DeduplicatesQuotedAndUnquotedForms()
    {
        var parsed = ExplorerMonitorService.ParseExcludedPaths("\"C:\\Temp\"\rC:\\Temp\r\"C:/Temp/\"");

        Assert.Equal([@"C:\Temp"], parsed);
    }

    [Fact]
    public void QuotedExcludedPath_MatchesUnquotedExplorerFolder()
    {
        var service = new ExplorerMonitorService(new AppSettings
        {
            ExcludedPaths = [@"""C:\Temp"""]
        });
        var openWindows = new[]
        {
            new ExplorerShellWindow(new IntPtr(1), @"C:\Temp\Cache", "Cache"),
            new ExplorerShellWindow(new IntPtr(2), @"C:\Docs", "Docs")
        };

        var actual = service.GetActualFolderGroups(openWindows);

        Assert.Single(actual);
        Assert.Equal(service.GetActualFolderGroups([openWindows[1]])[0], actual[0]);
    }
}
