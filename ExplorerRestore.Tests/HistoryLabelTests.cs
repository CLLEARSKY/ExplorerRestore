using System.Text.Json;
using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class HistoryLabelTests
{
    [Fact]
    public void GetHistory_LegacyJsonWithoutLabel_LoadsLabelAsNull()
    {
        using var folder = new TempHistoryFolder();
        var savedAt = new DateTime(2026, 3, 4, 12, 30, 45);
        folder.Write("legacy.json", $$"""
            {
              "SavedAt": "{{savedAt:O}}",
              "Windows": [
                { "Path": "C:\\Docs", "Title": "Docs", "Hwnd": 1, "WindowGroupId": 1, "TabIndex": 0 }
              ]
            }
            """);

        var history = folder.Monitor.GetHistory();

        var state = Assert.Single(history);
        Assert.Null(state.Label);
        Assert.Equal(savedAt, state.SavedAt);
        Assert.Equal(Path.Combine(folder.Path, "legacy.json"), state.FilePath);
    }

    [Fact]
    public void RenameHistory_TrimsWhitespaceAndPersistsLabelToExactFile()
    {
        using var folder = new TempHistoryFolder();
        var savedAt = new DateTime(2026, 5, 1, 9, 15, 0);
        var target = folder.WriteState("target.json", savedAt, label: null);
        var other = folder.WriteState("other.json", savedAt, label: "Keep me");

        var state = folder.Monitor.GetHistory().Single(item => item.FilePath == target);
        Assert.True(folder.Monitor.RenameHistory(state, "  Study workspace  "));

        Assert.Equal("Study workspace", state.Label);
        Assert.Equal("Study workspace", ReadLabel(target));
        Assert.Equal("Keep me", ReadLabel(other));
        Assert.DoesNotContain("FilePath", File.ReadAllText(target));
    }

    [Fact]
    public void RenameHistory_BlankOrWhitespace_ClearsLabel()
    {
        using var folder = new TempHistoryFolder();
        var path = folder.WriteState("labeled.json", new DateTime(2026, 6, 2, 8, 0, 0), "Old name");
        var state = Assert.Single(folder.Monitor.GetHistory());

        Assert.True(folder.Monitor.RenameHistory(state, "   "));

        Assert.Null(state.Label);
        Assert.Null(ReadLabel(path));
        Assert.Null(Assert.Single(folder.Monitor.GetHistory()).Label);
    }

    [Fact]
    public void RenameHistory_OverlyLongLabel_IsTrimmedAndCapped()
    {
        using var folder = new TempHistoryFolder();
        var path = folder.WriteState("long.json", new DateTime(2026, 7, 3, 10, 0, 0), label: null);
        var state = Assert.Single(folder.Monitor.GetHistory());
        var longLabel = "  " + new string('A', 120) + "  ";

        Assert.True(folder.Monitor.RenameHistory(state, longLabel));

        var expected = new string('A', ExplorerMonitorService.MaxHistoryLabelLength);
        Assert.Equal(expected, state.Label);
        Assert.Equal(expected, ReadLabel(path));
        Assert.Equal(100, state.Label!.Length);
    }

    [Fact]
    public void GetHistoryAndRenameHistory_SkipCorruptJsonFiles()
    {
        using var folder = new TempHistoryFolder();
        folder.Write("broken.json", "{ this is not json");
        var savedAt = new DateTime(2026, 8, 4, 11, 22, 33);
        var path = folder.WriteState("good.json", savedAt, label: null);

        var history = folder.Monitor.GetHistory();
        var state = Assert.Single(history);
        Assert.Equal(path, state.FilePath);

        state.FilePath = null;
        Assert.True(folder.Monitor.RenameHistory(state, "Recovered"));
        Assert.Equal("Recovered", ReadLabel(path));
        Assert.Equal("{ this is not json", File.ReadAllText(Path.Combine(folder.Path, "broken.json")));
    }

    private static string? ReadLabel(string path)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.TryGetProperty("Label", out var label) && label.ValueKind != JsonValueKind.Null
            ? label.GetString()
            : null;
    }

    private sealed class TempHistoryFolder : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ExplorerRestoreTests", Guid.NewGuid().ToString("N"));
        public ExplorerMonitorService Monitor { get; }

        public TempHistoryFolder()
        {
            Directory.CreateDirectory(Path);
            Monitor = new ExplorerMonitorService(new AppSettings(), Path);
        }

        public string Write(string fileName, string contents)
        {
            var filePath = System.IO.Path.Combine(Path, fileName);
            File.WriteAllText(filePath, contents);
            return filePath;
        }

        public string WriteState(string fileName, DateTime savedAt, string? label)
        {
            var state = new SavedState
            {
                SavedAt = savedAt,
                Label = label,
                Windows =
                [
                    new ExplorerWindowInfo { Path = @"C:\Docs", Title = "Docs", Hwnd = 1, WindowGroupId = 1, TabIndex = 0 }
                ]
            };
            return Write(fileName, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
        }

        public void Dispose()
        {
            try { Directory.Delete(Path, recursive: true); }
            catch { }
        }
    }
}
