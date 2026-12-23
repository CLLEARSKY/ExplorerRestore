using System.Text.Json;
using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class HistoryStoreTests
{
    [Fact]
    public void Cleanup_KeepsPinnedSnapshotsAndDoesNotReduceUnpinnedQuota()
    {
        var folder = CreateTempDirectory();
        try
        {
            WriteSnapshot(folder, "20260101_100000.json", At(10, 0), pinned: true);
            WriteSnapshot(folder, "20260101_100100.json", At(10, 1), pinned: false);
            WriteSnapshot(folder, "20260101_100200.json", At(10, 2), pinned: true);
            WriteSnapshot(folder, "20260101_100300.json", At(10, 3), pinned: false);
            WriteSnapshot(folder, "20260101_100400.json", At(10, 4), pinned: false);
            WriteSnapshot(folder, "20260101_100500.json", At(10, 5), pinned: false);

            HistoryStore.Cleanup(folder, keepCount: 2);

            var remaining = Directory.GetFiles(folder, "*.json").Select(path => Path.GetFileName(path)!).OrderBy(name => name).ToArray();
            Assert.Equal(
                ["20260101_100000.json", "20260101_100200.json", "20260101_100400.json", "20260101_100500.json"],
                remaining);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Load_ListsPinnedNewestFirstThenUnpinnedNewestFirst()
    {
        var folder = CreateTempDirectory();
        try
        {
            WriteSnapshot(folder, "20260101_100000.json", At(10, 0), pinned: true);
            WriteSnapshot(folder, "20260101_100100.json", At(10, 1), pinned: false);
            WriteSnapshot(folder, "20260101_100200.json", At(10, 2), pinned: true);
            WriteSnapshot(folder, "20260101_100300.json", At(10, 3), pinned: false);

            var history = HistoryStore.Load(folder);

            Assert.Equal(
                [At(10, 2), At(10, 0), At(10, 3), At(10, 1)],
                history.Select(state => state.SavedAt));
            Assert.Equal([true, true, false, false], history.Select(state => state.IsPinned));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Load_LegacyJsonWithoutIsPinned_DefaultsToFalse()
    {
        var folder = CreateTempDirectory();
        try
        {
            var path = Path.Combine(folder, "20260101_100000.json");
            File.WriteAllText(path, """{"SavedAt":"2026-01-01T10:00:00","Windows":[]}""");

            var state = Assert.Single(HistoryStore.Load(folder));

            Assert.False(state.IsPinned);
            Assert.Equal(path, state.FilePath);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void SetPinned_PersistsIsPinnedToDisk()
    {
        var folder = CreateTempDirectory();
        try
        {
            var path = Path.Combine(folder, "20260101_100000.json");
            File.WriteAllText(path, """{"SavedAt":"2026-01-01T10:00:00","Windows":[]}""");
            var loaded = Assert.Single(HistoryStore.Load(folder));

            HistoryStore.SetPinned(folder, loaded, isPinned: true);

            var json = File.ReadAllText(path);
            using var document = JsonDocument.Parse(json);
            Assert.True(document.RootElement.GetProperty("IsPinned").GetBoolean());
            Assert.False(document.RootElement.TryGetProperty("FilePath", out _));

            var pinned = Assert.Single(HistoryStore.Load(folder));
            Assert.True(pinned.IsPinned);

            HistoryStore.SetPinned(folder, new SavedState { SavedAt = pinned.SavedAt }, isPinned: false);
            Assert.False(Assert.Single(HistoryStore.Load(folder)).IsPinned);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void CorruptJson_DoesNotBreakLoadOrCleanup()
    {
        var folder = CreateTempDirectory();
        try
        {
            WriteSnapshot(folder, "20260101_100000.json", At(10, 0), pinned: false);
            WriteSnapshot(folder, "20260101_100100.json", At(10, 1), pinned: true);
            WriteSnapshot(folder, "20260101_100200.json", At(10, 2), pinned: false);
            WriteSnapshot(folder, "20260101_100300.json", At(10, 3), pinned: false);
            File.WriteAllText(Path.Combine(folder, "broken.json"), "{ not json");

            var history = HistoryStore.Load(folder);
            Assert.Equal(4, history.Count);
            Assert.DoesNotContain(history, state => state.FilePath?.EndsWith("broken.json") == true);

            HistoryStore.Cleanup(folder, keepCount: 1);

            Assert.True(File.Exists(Path.Combine(folder, "broken.json")));
            Assert.True(File.Exists(Path.Combine(folder, "20260101_100100.json")));
            Assert.True(File.Exists(Path.Combine(folder, "20260101_100300.json")));
            Assert.False(File.Exists(Path.Combine(folder, "20260101_100000.json")));
            Assert.False(File.Exists(Path.Combine(folder, "20260101_100200.json")));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static DateTime At(int hour, int minute) => new(2026, 1, 1, hour, minute, 0);

    private static void WriteSnapshot(string folder, string fileName, DateTime savedAt, bool pinned)
    {
        var state = new SavedState
        {
            SavedAt = savedAt,
            IsPinned = pinned,
            Windows = [new ExplorerWindowInfo { Path = @"C:\Docs" }]
        };
        File.WriteAllText(
            Path.Combine(folder, fileName),
            JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string CreateTempDirectory()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ExplorerRestoreTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }
}
