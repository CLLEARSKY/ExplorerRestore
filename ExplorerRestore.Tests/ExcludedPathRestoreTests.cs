using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class ExcludedPathRestoreTests
{
    [Fact]
    public void GetStaleWindowHandles_KeepsWindowWithOnlyExcludedTabs()
    {
        var service = CreateService(@"C:\Temp");
        var openWindows = new[]
        {
            Window(1, @"C:\Docs"),
            Window(2, @"C:\Temp"),
            Window(2, @"C:\Temp\Cache")
        };

        var stale = service.GetStaleWindowHandles(openWindows, [[@"C:\Docs"]]);

        Assert.DoesNotContain(new IntPtr(2), stale);
        Assert.Empty(stale);
    }

    [Fact]
    public void GetStaleWindowHandles_MarksUnmatchedNonExcludedWindowStale()
    {
        var service = CreateService(@"C:\Temp");
        var openWindows = new[]
        {
            Window(1, @"C:\Docs"),
            Window(3, @"C:\Other")
        };

        var stale = service.GetStaleWindowHandles(openWindows, [[@"C:\Docs"]]);

        Assert.Equal([new IntPtr(3)], stale);
    }

    [Fact]
    public void GetStaleWindowHandles_KeepsMatchingNonExcludedWindow()
    {
        var service = CreateService(@"C:\Temp");
        var openWindows = new[]
        {
            Window(1, @"C:\Docs"),
            Window(1, @"C:\Pics")
        };

        var stale = service.GetStaleWindowHandles(
            openWindows,
            [[@"C:\Docs", @"C:\Pics"]]);

        Assert.Empty(stale);
    }

    [Fact]
    public void GetActualFolderGroups_IgnoresExcludedTabsSoSavedStructureStillMatches()
    {
        var service = CreateService(@"C:\Temp");
        var openWindows = new[]
        {
            Window(1, @"C:\Docs"),
            Window(1, @"C:\Temp"),
            Window(2, @"C:\Temp\Cache")
        };
        var expected = service.GetActualFolderGroups([Window(9, @"C:\Docs")]);
        var actual = service.GetActualFolderGroups(openWindows);

        Assert.True(ExplorerMonitorService.FolderGroupsMatch(expected, actual, preserveTabOrder: false));
        Assert.Single(actual);
        Assert.Equal(expected[0], actual[0]);
    }

    private static ExplorerMonitorService CreateService(params string[] excludedPaths) =>
        new(new AppSettings { ExcludedPaths = [.. excludedPaths] });

    private static ExplorerShellWindow Window(int hwnd, string path) =>
        new(new IntPtr(hwnd), path, Path.GetFileName(path));
}
