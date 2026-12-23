using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class SessionTransferTests
{
    [Fact]
    public void SerializeAndParse_RoundTrip_PreservesWindowsAndSavedAt()
    {
        var savedAt = new DateTime(2026, 3, 15, 14, 30, 0, DateTimeKind.Local);
        var original = new SavedState
        {
            SavedAt = savedAt,
            Windows =
            [
                Window(@"C:\Docs", "Documents", groupId: 1, tabIndex: 0),
                Window(@"C:\Pics", "Pictures", groupId: 1, tabIndex: 1)
            ]
        };

        var json = SessionTransfer.Serialize(original);
        var restored = SessionTransfer.Parse(json);

        Assert.Contains('\n', json);
        Assert.Equal(savedAt, restored.SavedAt);
        Assert.Equal(2, restored.Windows.Count);
        Assert.Equal(@"C:\Docs", restored.Windows[0].Path);
        Assert.Equal("Documents", restored.Windows[0].Title);
        Assert.Equal(1, restored.Windows[0].WindowGroupId);
        Assert.Equal(@"C:\Pics", restored.Windows[1].Path);
        Assert.Equal(1, restored.Windows[1].TabIndex);
    }

    [Fact]
    public void Parse_FiltersNullAndBlankWindowEntries()
    {
        const string json = """
            {
              "SavedAt": "2026-03-15T14:30:00",
              "Windows": [
                null,
                { "Path": "   ", "Title": "Blank" },
                { "Path": "", "Title": "Empty" },
                { "Path": "C:\\Keep", "Title": "Keep" }
              ]
            }
            """;

        var state = SessionTransfer.Parse(json);

        var window = Assert.Single(state.Windows);
        Assert.Equal(@"C:\Keep", window.Path);
        Assert.Equal("Keep", window.Title);
    }

    [Fact]
    public void Parse_DefaultSavedAt_FallsBackToNow()
    {
        const string json = """
            {
              "Windows": [
                { "Path": "C:\\Docs" }
              ]
            }
            """;

        var before = DateTime.Now.AddSeconds(-2);
        var state = SessionTransfer.Parse(json);
        var after = DateTime.Now.AddSeconds(2);

        Assert.NotEqual(default, state.SavedAt);
        Assert.InRange(state.SavedAt, before, after);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_EmptyJson_ThrowsInvalidDataException(string? json)
    {
        Assert.Throws<InvalidDataException>(() => SessionTransfer.Parse(json));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("not json")]
    [InlineData("[1, 2")]
    public void Parse_InvalidJson_ThrowsFormatException(string json)
    {
        Assert.Throws<FormatException>(() => SessionTransfer.Parse(json));
    }

    [Fact]
    public void Parse_NullSavedState_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() => SessionTransfer.Parse("null"));
    }

    [Theory]
    [InlineData("""{ "SavedAt": "2026-03-15T14:30:00", "Windows": [] }""")]
    [InlineData("""{ "SavedAt": "2026-03-15T14:30:00" }""")]
    [InlineData("""{ "SavedAt": "2026-03-15T14:30:00", "Windows": null }""")]
    [InlineData("""{ "Windows": [ null, { "Path": "  " } ] }""")]
    public void Parse_NoUsableWindows_ThrowsInvalidDataException(string json)
    {
        Assert.Throws<InvalidDataException>(() => SessionTransfer.Parse(json));
    }

    [Fact]
    public void Serialize_NullOrEmptyState_ThrowsInvalidDataException()
    {
        Assert.Throws<InvalidDataException>(() => SessionTransfer.Serialize(null));
        Assert.Throws<InvalidDataException>(() => SessionTransfer.Serialize(new SavedState()));
        Assert.Throws<InvalidDataException>(() => SessionTransfer.Serialize(new SavedState
        {
            Windows = [Window("  ")]
        }));
    }

    [Fact]
    public void ExportAndImportFile_RoundTrip_UsesTempDirectory()
    {
        var folder = Path.Combine(Path.GetTempPath(), "ExplorerRestoreTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "explorer-session.json");
        try
        {
            var original = new SavedState
            {
                SavedAt = new DateTime(2026, 4, 1, 9, 15, 0, DateTimeKind.Local),
                Windows = [Window(@"D:\Work", "Work")]
            };

            SessionTransfer.ExportToFile(original, path);
            var imported = SessionTransfer.ImportFromFile(path);

            Assert.True(File.Exists(path));
            Assert.Contains(@"D:\\Work", File.ReadAllText(path));
            Assert.Equal(original.SavedAt, imported.SavedAt);
            Assert.Equal(@"D:\Work", Assert.Single(imported.Windows).Path);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private static ExplorerWindowInfo Window(string path, string title = "", int groupId = 0, int tabIndex = 0) => new()
    {
        Path = path,
        Title = title,
        WindowGroupId = groupId,
        TabIndex = tabIndex
    };
}
