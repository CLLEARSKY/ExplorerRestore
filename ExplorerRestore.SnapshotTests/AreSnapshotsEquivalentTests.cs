using ExplorerRestore.Services;
using Xunit;

namespace ExplorerRestore.SnapshotTests;

public class AreSnapshotsEquivalentTests
{
    [Fact]
    public void NullPreviousState_ReturnsFalse()
    {
        var current = new[] { Window(@"C:\Docs", groupId: 1) };

        Assert.False(ExplorerMonitorService.AreSnapshotsEquivalent(null, current));
    }

    [Fact]
    public void IdenticalSnapshots_IgnoresSavedAtHwndTitleGroupIdAndGroupOrder()
    {
        var previous = State(
            savedAt: new DateTime(2026, 1, 1, 8, 0, 0),
            Window(@"C:\Docs", groupId: 1, tabIndex: 0, hwnd: 11, title: "Docs", left: 10, top: 20, width: 800, height: 600),
            Window(@"C:\Pics", groupId: 1, tabIndex: 1, hwnd: 11, title: "Pics", left: 10, top: 20, width: 800, height: 600),
            Window(@"C:\Music", groupId: 2, tabIndex: 0, hwnd: 22, title: "Music", left: 40, top: 50, width: 640, height: 480, maximized: true));

        var current = new[]
        {
            Window(@"C:\Music", groupId: 9, tabIndex: 0, hwnd: 99, title: "Renamed Music", left: 40, top: 50, width: 640, height: 480, maximized: true),
            Window(@"C:\Docs", groupId: 8, tabIndex: 0, hwnd: 88, title: "Renamed Docs", left: 10, top: 20, width: 800, height: 600),
            Window(@"C:\Pics", groupId: 8, tabIndex: 1, hwnd: 88, title: "Renamed Pics", left: 10, top: 20, width: 800, height: 600)
        };

        Assert.True(ExplorerMonitorService.AreSnapshotsEquivalent(previous, current));
        Assert.Equal(2, ExplorerMonitorService.GetStateWindowGroups(previous).Count);
        Assert.Equal(2, ExplorerMonitorService.GetStateWindowGroups(new SavedState { Windows = current.ToList() }).Count);
    }

    [Fact]
    public void PathCaseAndTrailingSlashDifferences_ReturnsTrue()
    {
        var previous = State(
            savedAt: DateTime.Now,
            Window(@"C:\Users\Name\Documents\", groupId: 1, left: 1, top: 2, width: 3, height: 4));
        var current = new[]
        {
            Window(@"c:\users\name\documents", groupId: 1, left: 1, top: 2, width: 3, height: 4)
        };

        Assert.True(ExplorerMonitorService.AreSnapshotsEquivalent(previous, current));
    }

    [Fact]
    public void AddedTab_ReturnsFalse()
    {
        var previous = State(
            savedAt: DateTime.Now,
            Window(@"C:\Docs", groupId: 1, tabIndex: 0));
        var current = new[]
        {
            Window(@"C:\Docs", groupId: 1, tabIndex: 0),
            Window(@"C:\Pics", groupId: 1, tabIndex: 1)
        };

        Assert.False(ExplorerMonitorService.AreSnapshotsEquivalent(previous, current));
    }

    [Fact]
    public void RemovedTab_ReturnsFalse()
    {
        var previous = State(
            savedAt: DateTime.Now,
            Window(@"C:\Docs", groupId: 1, tabIndex: 0),
            Window(@"C:\Pics", groupId: 1, tabIndex: 1));
        var current = new[] { Window(@"C:\Docs", groupId: 1, tabIndex: 0) };

        Assert.False(ExplorerMonitorService.AreSnapshotsEquivalent(previous, current));
    }

    [Fact]
    public void ReorderedTabsWithinWindow_ReturnsFalse()
    {
        var previous = State(
            savedAt: DateTime.Now,
            Window(@"C:\Docs", groupId: 1, tabIndex: 0),
            Window(@"C:\Pics", groupId: 1, tabIndex: 1));
        var current = new[]
        {
            Window(@"C:\Pics", groupId: 1, tabIndex: 0),
            Window(@"C:\Docs", groupId: 1, tabIndex: 1)
        };

        Assert.False(ExplorerMonitorService.AreSnapshotsEquivalent(previous, current));
    }

    [Theory]
    [InlineData(100, 20, 800, 600, false)]
    [InlineData(10, 200, 800, 600, false)]
    [InlineData(10, 20, 900, 600, false)]
    [InlineData(10, 20, 800, 700, false)]
    [InlineData(10, 20, 800, 600, true)]
    public void MovedResizedOrMaximizedWindow_ReturnsFalse(int left, int top, int width, int height, bool maximized)
    {
        var previous = State(
            savedAt: DateTime.Now,
            Window(@"C:\Docs", groupId: 1, left: 10, top: 20, width: 800, height: 600));
        var current = new[]
        {
            Window(@"C:\Docs", groupId: 1, left: left, top: top, width: width, height: height, maximized: maximized)
        };

        Assert.False(ExplorerMonitorService.AreSnapshotsEquivalent(previous, current));
    }

    [Fact]
    public void DuplicateIdenticalWindowGroups_AreMatchedAsMultiset()
    {
        var previous = State(
            savedAt: DateTime.Now,
            Window(@"C:\Docs", groupId: 1, left: 10, top: 20, width: 800, height: 600),
            Window(@"C:\Docs", groupId: 2, left: 10, top: 20, width: 800, height: 600));
        var oneGroup = new[]
        {
            Window(@"C:\Docs", groupId: 1, left: 10, top: 20, width: 800, height: 600)
        };
        var twoMatchingGroups = new[]
        {
            Window(@"C:\Docs", groupId: 7, hwnd: 70, left: 10, top: 20, width: 800, height: 600),
            Window(@"C:\Docs", groupId: 8, hwnd: 80, left: 10, top: 20, width: 800, height: 600)
        };
        var oneMatchAndOneDifferent = new[]
        {
            Window(@"C:\Docs", groupId: 1, left: 10, top: 20, width: 800, height: 600),
            Window(@"C:\Pics", groupId: 2, left: 10, top: 20, width: 800, height: 600)
        };

        Assert.False(ExplorerMonitorService.AreSnapshotsEquivalent(previous, oneGroup));
        Assert.True(ExplorerMonitorService.AreSnapshotsEquivalent(previous, twoMatchingGroups));
        Assert.False(ExplorerMonitorService.AreSnapshotsEquivalent(previous, oneMatchAndOneDifferent));
    }

    [Fact]
    public void InvalidPath_DoesNotThrowAndStillCompares()
    {
        var previous = State(savedAt: DateTime.Now, Window("\0invalid", groupId: 1));
        var current = new[] { Window("\0invalid", groupId: 2, hwnd: 5, title: "Other") };

        var equivalent = ExplorerMonitorService.AreSnapshotsEquivalent(previous, current);

        Assert.True(equivalent);
    }

    private static SavedState State(DateTime savedAt, params ExplorerWindowInfo[] windows) => new()
    {
        SavedAt = savedAt,
        Windows = windows.ToList()
    };

    private static ExplorerWindowInfo Window(
        string path,
        int groupId,
        int tabIndex = 0,
        long hwnd = 1,
        string title = "Window",
        int left = 0,
        int top = 0,
        int width = 0,
        int height = 0,
        bool maximized = false) => new()
    {
        Path = path,
        Title = title,
        Hwnd = hwnd,
        WindowGroupId = groupId,
        TabIndex = tabIndex,
        WindowLeft = left,
        WindowTop = top,
        WindowWidth = width,
        WindowHeight = height,
        IsMaximized = maximized
    };
}
