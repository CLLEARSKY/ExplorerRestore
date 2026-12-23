using System.Text.Json;
using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class HistoryStoreTests
{
    [Fact]
    public void Cleanup_PreservesPinnedAndKeepsUnpinnedLimit()
    {
        var folder = CreateTempDirectory();
        try
        {
            WriteState(folder, "old.json", new DateTime(2026, 1, 1, 10, 0, 0), pinned: false, label: null);
            WriteState(folder, "pinned.json", new DateTime(2026, 1, 1, 11, 0, 0), pinned: true, label: null);
            WriteState(folder, "new.json", new DateTime(2026, 1, 1, 12, 0, 0), pinned: false, label: null);

            HistoryStore.Cleanup(folder, keepCount: 1);

            Assert.False(File.Exists(Path.Combine(folder, "old.json")));
            Assert.True(File.Exists(Path.Combine(folder, "pinned.json")));
            Assert.True(File.Exists(Path.Combine(folder, "new.json")));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void SetPinned_PersistsStateAndDoesNotWriteFilePath()
    {
        var folder = CreateTempDirectory();
        try
        {
            var path = WriteState(folder, "session.json", new DateTime(2026, 1, 2, 10, 0, 0), pinned: false, label: null);
            var state = Assert.Single(HistoryStore.Load(folder));

            HistoryStore.SetPinned(folder, state, isPinned: true);

            Assert.True(state.IsPinned);
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            Assert.True(document.RootElement.GetProperty("IsPinned").GetBoolean());
            Assert.False(document.RootElement.TryGetProperty("FilePath", out _));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Rename_PersistsLabelToExactHistoryFile()
    {
        var folder = CreateTempDirectory();
        try
        {
            var target = WriteState(folder, "target.json", new DateTime(2026, 2, 1, 10, 0, 0), pinned: false, label: null);
            _ = WriteState(folder, "other.json", new DateTime(2026, 2, 1, 10, 0, 0), pinned: false, label: "Keep");
            var state = HistoryStore.Load(folder).Single(item => item.FilePath == target);

            Assert.True(HistoryStore.Rename(folder, state, "Study workspace"));

            Assert.Equal("Study workspace", state.Label);
            Assert.Contains("Study workspace", File.ReadAllText(target));
            Assert.Contains("Keep", File.ReadAllText(Path.Combine(folder, "other.json")));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void Load_SortsPinnedBeforeUnpinned()
    {
        var folder = CreateTempDirectory();
        try
        {
            WriteState(folder, "first.json", new DateTime(2026, 3, 1, 10, 0, 0), pinned: false, label: null);
            WriteState(folder, "pinned.json", new DateTime(2026, 3, 1, 9, 0, 0), pinned: true, label: null);

            var history = HistoryStore.Load(folder);

            Assert.True(history[0].IsPinned);
            Assert.False(history[1].IsPinned);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static string CreateTempDirectory()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ExplorerRestoreTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static string WriteState(string folder, string fileName, DateTime savedAt, bool pinned, string? label)
    {
        var state = new SavedState
        {
            SavedAt = savedAt,
            IsPinned = pinned,
            Label = label,
            Windows = [new ExplorerWindowInfo { Path = @"C:\Docs" }]
        };
        var path = Path.Combine(folder, fileName);
        File.WriteAllText(path, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
        return path;
    }
}
