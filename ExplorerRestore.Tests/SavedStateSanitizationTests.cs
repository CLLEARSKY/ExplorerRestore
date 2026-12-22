using System.Text.Json;
using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class SavedStateSanitizationTests : IDisposable
{
    private readonly string _appFolder;
    private readonly string _stateFilePath;
    private readonly string _historyFolder;
    private readonly ExplorerMonitorService _monitor;

    public SavedStateSanitizationTests()
    {
        _appFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ExplorerRestore");
        _stateFilePath = Path.Combine(_appFolder, "state.json");
        _historyFolder = Path.Combine(_appFolder, "history");
        Directory.CreateDirectory(_historyFolder);
        ClearSavedFiles();
        _monitor = new ExplorerMonitorService(new AppSettings());
    }

    public void Dispose() => ClearSavedFiles();

    [Fact]
    public async Task LoadLastStateAsync_WindowsNull_ReturnsEmptyList()
    {
        await File.WriteAllTextAsync(_stateFilePath, """{"SavedAt":"2026-12-22T05:01:00","Windows":null}""");

        var state = await _monitor.LoadLastStateAsync();

        Assert.NotNull(state);
        Assert.NotNull(state.Windows);
        Assert.Empty(state.Windows);
        Assert.Equal(new DateTime(2026, 12, 22, 5, 1, 0), state.SavedAt);
    }

    [Fact]
    public async Task LoadLastStateAsync_DropsNullAndBlankEntries_AndNormalizesTitle()
    {
        await File.WriteAllTextAsync(_stateFilePath, """
            {
              "SavedAt": "2026-12-22T05:01:00",
              "Windows": [
                null,
                { "Path": null, "Title": null },
                { "Path": "   ", "Title": "Blank" },
                { "Path": "C:\\Docs", "Title": null, "WindowGroupId": 1, "TabIndex": 0 }
              ]
            }
            """);

        var state = await _monitor.LoadLastStateAsync();

        Assert.NotNull(state);
        var window = Assert.Single(state.Windows);
        Assert.Equal(@"C:\Docs", window.Path);
        Assert.Equal(string.Empty, window.Title);
        Assert.Equal(1, window.WindowGroupId);
    }

    [Fact]
    public void GetHistory_SanitizesMalformedSnapshots()
    {
        File.WriteAllText(Path.Combine(_historyFolder, "20261222_050100.json"),
            """{"SavedAt":"2026-12-22T05:01:00","Windows":null}""");
        File.WriteAllText(Path.Combine(_historyFolder, "20261222_050200.json"), """
            {
              "SavedAt": "2026-12-22T05:02:00",
              "Windows": [
                null,
                { "Path": null, "Title": "Missing" },
                { "Path": "\t", "Title": null },
                { "Path": "C:\\Pics", "Title": null }
              ]
            }
            """);

        var history = _monitor.GetHistory();

        Assert.Equal(2, history.Count);
        Assert.All(history, state => Assert.NotNull(state.Windows));
        Assert.Empty(history.Single(state => state.SavedAt == new DateTime(2026, 12, 22, 5, 1, 0)).Windows);

        var sanitized = Assert.Single(history.Single(state => state.SavedAt == new DateTime(2026, 12, 22, 5, 2, 0)).Windows);
        Assert.Equal(@"C:\Pics", sanitized.Path);
        Assert.Equal(string.Empty, sanitized.Title);
    }

    [Fact]
    public void GetHistory_SkipsCorruptJson_AndLoadsValidAndSanitizedSnapshots()
    {
        File.WriteAllText(Path.Combine(_historyFolder, "20261222_010000.json"), "{ not json");
        File.WriteAllText(Path.Combine(_historyFolder, "20261222_020000.json"), """
            {
              "SavedAt": "2026-12-22T02:00:00",
              "Windows": [
                {
                  "Path": "C:\\Docs",
                  "Title": "Docs",
                  "Hwnd": 11,
                  "WindowGroupId": 1,
                  "TabIndex": 0,
                  "WindowLeft": 40,
                  "WindowTop": 50,
                  "WindowWidth": 800,
                  "WindowHeight": 600,
                  "IsMaximized": false
                }
              ]
            }
            """);
        File.WriteAllText(Path.Combine(_historyFolder, "20261222_030000.json"),
            """{"SavedAt":"2026-12-22T03:00:00","Windows":[null,{"Path":"C:\\Music","Title":null}]}""");

        var history = _monitor.GetHistory();

        Assert.Equal(2, history.Count);
        Assert.DoesNotContain(history, state => state.Windows == null);

        var valid = history.Single(state => state.SavedAt == new DateTime(2026, 12, 22, 2, 0, 0));
        var validWindow = Assert.Single(valid.Windows);
        Assert.Equal(@"C:\Docs", validWindow.Path);
        Assert.Equal("Docs", validWindow.Title);
        Assert.Equal(11, validWindow.Hwnd);
        Assert.Equal(1, validWindow.WindowGroupId);
        Assert.Equal(40, validWindow.WindowLeft);
        Assert.Equal(800, validWindow.WindowWidth);

        var sanitized = history.Single(state => state.SavedAt == new DateTime(2026, 12, 22, 3, 0, 0));
        var sanitizedWindow = Assert.Single(sanitized.Windows);
        Assert.Equal(@"C:\Music", sanitizedWindow.Path);
        Assert.Equal(string.Empty, sanitizedWindow.Title);
    }

    [Fact]
    public void DeleteHistory_DoesNotThrow_WhenHistoryContainsNullWindows()
    {
        var savedAt = new DateTime(2026, 12, 22, 6, 0, 0);
        File.WriteAllText(Path.Combine(_historyFolder, "20261222_060000.json"),
            """{"SavedAt":"2026-12-22T06:00:00","Windows":null}""");

        _monitor.DeleteHistory(new SavedState { SavedAt = savedAt, Windows = new() });

        Assert.Empty(Directory.GetFiles(_historyFolder, "*.json"));
    }

    [Fact]
    public async Task ValidSnapshot_RoundTripsThroughStateAndHistory()
    {
        var original = new SavedState
        {
            SavedAt = new DateTime(2026, 12, 22, 8, 15, 30),
            Windows =
            [
                Window(@"C:\Docs", "Docs", hwnd: 100, groupId: 1, tabIndex: 0, left: 10, top: 20, width: 900, height: 700, maximized: false),
                Window(@"C:\Pics", "Pics", hwnd: 100, groupId: 1, tabIndex: 1, left: 10, top: 20, width: 900, height: 700, maximized: false),
                Window(@"C:\Music", "Music", hwnd: 200, groupId: 2, tabIndex: 0, left: 80, top: 90, width: 640, height: 480, maximized: true)
            ]
        };
        var json = JsonSerializer.Serialize(original, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_stateFilePath, json);
        await File.WriteAllTextAsync(Path.Combine(_historyFolder, "20261222_081530.json"), json);

        var loaded = await _monitor.LoadLastStateAsync();
        var history = Assert.Single(_monitor.GetHistory());

        Assert.NotNull(loaded);
        AssertRoundTrip(original, loaded);
        AssertRoundTrip(original, history);

        var groups = ExplorerMonitorService.GetStateWindowGroups(loaded);
        Assert.Equal(2, groups.Count);
        Assert.Equal([@"C:\Docs", @"C:\Pics"], groups[0].Select(window => window.Path));
        Assert.Equal([@"C:\Music"], groups[1].Select(window => window.Path));
    }

    [Fact]
    public void GetStateWindowGroups_NullWindows_ReturnsEmpty()
    {
        var groups = ExplorerMonitorService.GetStateWindowGroups(new SavedState { Windows = null! });

        Assert.Empty(groups);
    }

    [Fact]
    public void GetStateWindowGroups_SkipsNullItemsAndBlankPaths()
    {
        var state = new SavedState
        {
            Windows =
            [
                null!,
                new ExplorerWindowInfo { Path = null!, Title = "Missing", WindowGroupId = 1 },
                new ExplorerWindowInfo { Path = "   ", Title = "Blank", WindowGroupId = 1 },
                Window(@"C:\Docs", "Docs", hwnd: 1, groupId: 2, tabIndex: 0),
                null!,
                Window(@"C:\Pics", "Pics", hwnd: 1, groupId: 2, tabIndex: 1)
            ]
        };

        var groups = ExplorerMonitorService.GetStateWindowGroups(state);

        var group = Assert.Single(groups);
        Assert.Equal([@"C:\Docs", @"C:\Pics"], group.Select(window => window.Path));
    }

    private void ClearSavedFiles()
    {
        if (File.Exists(_stateFilePath))
            File.Delete(_stateFilePath);
        if (!Directory.Exists(_historyFolder)) return;
        foreach (var file in Directory.GetFiles(_historyFolder, "*.json"))
            File.Delete(file);
    }

    private static ExplorerWindowInfo Window(
        string path,
        string title,
        long hwnd,
        int groupId,
        int tabIndex,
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

    private static void AssertRoundTrip(SavedState expected, SavedState actual)
    {
        Assert.Equal(expected.SavedAt, actual.SavedAt);
        Assert.Equal(expected.Windows.Count, actual.Windows.Count);
        for (var i = 0; i < expected.Windows.Count; i++)
        {
            var left = expected.Windows[i];
            var right = actual.Windows[i];
            Assert.Equal(left.Path, right.Path);
            Assert.Equal(left.Title, right.Title);
            Assert.Equal(left.Hwnd, right.Hwnd);
            Assert.Equal(left.WindowGroupId, right.WindowGroupId);
            Assert.Equal(left.TabIndex, right.TabIndex);
            Assert.Equal(left.WindowLeft, right.WindowLeft);
            Assert.Equal(left.WindowTop, right.WindowTop);
            Assert.Equal(left.WindowWidth, right.WindowWidth);
            Assert.Equal(left.WindowHeight, right.WindowHeight);
            Assert.Equal(left.IsMaximized, right.IsMaximized);
        }
    }
}
