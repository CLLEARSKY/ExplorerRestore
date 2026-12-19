using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class ExplorerMonitorServiceTests
{
    [Fact]
    public void GetStateWindowGroups_EmptyList_ReturnsNoGroups()
    {
        var groups = ExplorerMonitorService.GetStateWindowGroups(new SavedState());

        Assert.Empty(groups);
    }

    [Fact]
    public void GetStateWindowGroups_GroupsByWindowGroupId()
    {
        var state = new SavedState
        {
            Windows =
            [
                Window(@"C:\Docs", groupId: 1, tabIndex: 0),
                Window(@"C:\Pics", groupId: 2, tabIndex: 0),
                Window(@"C:\Music", groupId: 1, tabIndex: 1)
            ]
        };

        var groups = ExplorerMonitorService.GetStateWindowGroups(state);

        Assert.Equal(2, groups.Count);
        Assert.Equal([@"C:\Docs", @"C:\Music"], groups[0].Select(window => window.Path));
        Assert.Equal([@"C:\Pics"], groups[1].Select(window => window.Path));
    }

    [Fact]
    public void GetStateWindowGroups_KeepsTabIndexSoCallersCanSort()
    {
        var state = new SavedState
        {
            Windows =
            [
                Window(@"C:\Music", groupId: 1, tabIndex: 2),
                Window(@"C:\Docs", groupId: 1, tabIndex: 0),
                Window(@"C:\Pics", groupId: 1, tabIndex: 1)
            ]
        };

        var group = Assert.Single(ExplorerMonitorService.GetStateWindowGroups(state));
        var ordered = group.OrderBy(window => window.TabIndex).Select(window => window.Path).ToList();

        Assert.Equal([@"C:\Docs", @"C:\Pics", @"C:\Music"], ordered);
    }

    [Fact]
    public void GetStateWindowGroups_UngroupedWindows_FallBackToHwndThenIndex()
    {
        var state = new SavedState
        {
            Windows =
            [
                Window(@"C:\A", groupId: 0, tabIndex: 0, hwnd: 10),
                Window(@"C:\B", groupId: 0, tabIndex: 1, hwnd: 10),
                Window(@"C:\C", groupId: 0, tabIndex: 0, hwnd: 0),
                Window(@"C:\D", groupId: 0, tabIndex: 0, hwnd: 0)
            ]
        };

        var groups = ExplorerMonitorService.GetStateWindowGroups(state);

        Assert.Equal(3, groups.Count);
        Assert.Equal([@"C:\A", @"C:\B"], groups[0].Select(window => window.Path));
        Assert.Equal([@"C:\C"], groups[1].Select(window => window.Path));
        Assert.Equal([@"C:\D"], groups[2].Select(window => window.Path));
    }

    [Fact]
    public void NormalizeFolderPath_TrimsTrailingSeparators()
    {
        var folder = CreateTempDirectory();
        try
        {
            var withSlash = folder + Path.DirectorySeparatorChar;

            Assert.Equal(
                ExplorerMonitorService.NormalizeFolderPath(folder),
                ExplorerMonitorService.NormalizeFolderPath(withSlash));
            Assert.False(ExplorerMonitorService.NormalizeFolderPath(withSlash)
                .EndsWith(Path.DirectorySeparatorChar));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void GetFolderPath_AndNormalize_UseParentFolderForExistingFiles()
    {
        var folder = CreateTempDirectory();
        var file = Path.Combine(folder, "note.txt");
        File.WriteAllText(file, "x");
        try
        {
            Assert.Equal(folder, ExplorerMonitorService.GetFolderPath(file));
            Assert.Equal(
                ExplorerMonitorService.NormalizeFolderPath(folder),
                ExplorerMonitorService.NormalizeFolderPath(file));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void GetFolderPath_LeavesDirectoriesAndMissingPathsUnchanged()
    {
        var folder = CreateTempDirectory();
        try
        {
            var missing = Path.Combine(folder, "missing");

            Assert.Equal(folder, ExplorerMonitorService.GetFolderPath(folder));
            Assert.Equal(missing, ExplorerMonitorService.GetFolderPath(missing));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void NormalizeFolderPath_EmptyOrWhitespace_DoesNotThrow(string path)
    {
        var result = ExplorerMonitorService.NormalizeFolderPath(path);

        Assert.NotNull(result);
        if (path.Length == 0)
            Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void NormalizeFolderPath_FileUri_DoesNotThrow()
    {
        var folder = CreateTempDirectory();
        try
        {
            var uri = new Uri(folder).AbsoluteUri;
            var result = ExplorerMonitorService.NormalizeFolderPath(uri);

            Assert.False(string.IsNullOrWhiteSpace(result));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void FolderGroupMatches_HonorsOrderedAndUnorderedTabs()
    {
        string[] expected = [@"C:\Docs", @"C:\Pics"];
        string[] reversed = [@"C:\Pics", @"C:\Docs"];
        string[] differentCase = [@"c:\docs", @"c:\pics"];

        Assert.True(ExplorerMonitorService.FolderGroupMatches(expected, expected, preserveTabOrder: true));
        Assert.True(ExplorerMonitorService.FolderGroupMatches(expected, differentCase, preserveTabOrder: true));
        Assert.False(ExplorerMonitorService.FolderGroupMatches(expected, reversed, preserveTabOrder: true));
        Assert.True(ExplorerMonitorService.FolderGroupMatches(expected, reversed, preserveTabOrder: false));
    }

    [Fact]
    public void FolderGroupMatches_RejectsMismatchedCountsOrPaths()
    {
        string[] expected = [@"C:\Docs", @"C:\Pics"];

        Assert.False(ExplorerMonitorService.FolderGroupMatches(expected, [@"C:\Docs"], preserveTabOrder: false));
        Assert.False(ExplorerMonitorService.FolderGroupMatches(expected, [@"C:\Docs", @"C:\Music"], preserveTabOrder: false));
        Assert.False(ExplorerMonitorService.FolderGroupMatches(expected, [@"C:\Docs", @"C:\Music"], preserveTabOrder: true));
    }

    [Fact]
    public void FolderGroupsMatch_AllowsGroupsInAnyOrder()
    {
        List<List<string>> expected =
        [
            [@"C:\Docs", @"C:\Pics"],
            [@"C:\Music"]
        ];
        List<List<string>> actual =
        [
            [@"C:\Music"],
            [@"C:\Pics", @"C:\Docs"]
        ];

        Assert.True(ExplorerMonitorService.FolderGroupsMatch(expected, actual, preserveTabOrder: false));
        Assert.False(ExplorerMonitorService.FolderGroupsMatch(expected, actual, preserveTabOrder: true));
    }

    [Fact]
    public void FolderGroupsMatch_RejectsMismatchedGroupCounts()
    {
        List<List<string>> expected = [[@"C:\Docs"], [@"C:\Pics"]];
        List<List<string>> actual = [[@"C:\Docs"]];

        Assert.False(ExplorerMonitorService.FolderGroupsMatch(expected, actual, preserveTabOrder: false));
    }

    private static ExplorerWindowInfo Window(string path, int groupId, int tabIndex, long hwnd = 0) => new()
    {
        Path = path,
        WindowGroupId = groupId,
        TabIndex = tabIndex,
        Hwnd = hwnd
    };

    private static string CreateTempDirectory()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ExplorerRestoreTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }
}
