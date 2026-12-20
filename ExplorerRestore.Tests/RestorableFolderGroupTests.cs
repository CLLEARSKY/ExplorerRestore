using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class RestorableFolderGroupTests
{
    [Fact]
    public void EmptySnapshot_HasNoRestorableGroups()
    {
        var monitor = CreateMonitor();

        Assert.Empty(monitor.GetRestorableFolderGroups(new SavedState()));
    }

    [Fact]
    public void BlankAndUncreatableSnapshot_HasNoRestorableGroups()
    {
        var root = CreateTempDirectory();
        try
        {
            var blocker = Path.Combine(root, "not-a-folder");
            File.WriteAllText(blocker, "x");
            var uncreatable = Path.Combine(blocker, "child");
            var monitor = CreateMonitor();
            var state = new SavedState
            {
                Windows =
                [
                    Window("", groupId: 1),
                    Window("   ", groupId: 2),
                    Window(uncreatable, groupId: 3)
                ]
            };

            Assert.Empty(monitor.GetRestorableFolderGroups(state));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void MixedGroup_DropsUncreatablePathAndKeepsRestorablePath()
    {
        var root = CreateTempDirectory();
        try
        {
            var restorable = Directory.CreateDirectory(Path.Combine(root, "Work")).FullName;
            var blocker = Path.Combine(root, "not-a-folder");
            File.WriteAllText(blocker, "x");
            var uncreatable = Path.Combine(blocker, "child");
            var monitor = CreateMonitor();
            var state = new SavedState
            {
                Windows =
                [
                    Window(restorable, groupId: 1, tabIndex: 0),
                    Window(uncreatable, groupId: 1, tabIndex: 1)
                ]
            };

            var groups = monitor.GetRestorableFolderGroups(state);

            var group = Assert.Single(groups);
            Assert.Equal([Normalize(restorable)], group);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void GroupWithOnlyUncreatablePaths_IsDropped()
    {
        var root = CreateTempDirectory();
        try
        {
            var restorable = Directory.CreateDirectory(Path.Combine(root, "Work")).FullName;
            var blocker = Path.Combine(root, "not-a-folder");
            File.WriteAllText(blocker, "x");
            var monitor = CreateMonitor();
            var state = new SavedState
            {
                Windows =
                [
                    Window(Path.Combine(blocker, "one"), groupId: 1, tabIndex: 0),
                    Window(Path.Combine(blocker, "two"), groupId: 1, tabIndex: 1),
                    Window(restorable, groupId: 2, tabIndex: 0)
                ]
            };

            var groups = monitor.GetRestorableFolderGroups(state);

            var group = Assert.Single(groups);
            Assert.Equal([Normalize(restorable)], group);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void MissingFolder_IsCreatedAndIncluded()
    {
        var root = CreateTempDirectory();
        try
        {
            var missing = Path.Combine(root, "Created");
            var monitor = CreateMonitor();
            var state = new SavedState
            {
                Windows = [Window(missing, groupId: 1)]
            };

            var groups = monitor.GetRestorableFolderGroups(state);

            Assert.True(Directory.Exists(missing));
            var group = Assert.Single(groups);
            Assert.Equal([Normalize(missing)], group);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static ExplorerMonitorService CreateMonitor() =>
        new(new AppSettings { RestoreTabOrderAndWindowPosition = true });

    private static ExplorerWindowInfo Window(string path, int groupId, int tabIndex = 0) => new()
    {
        Path = path,
        WindowGroupId = groupId,
        TabIndex = tabIndex
    };

    private static string CreateTempDirectory()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ExplorerRestoreTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static string Normalize(string path) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
}
