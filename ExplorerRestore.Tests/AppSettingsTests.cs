using System.Text.Json;
using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class AppSettingsTests
{
    [Fact]
    public void Defaults_MatchExpectedValues()
    {
        var settings = new AppSettings();

        Assert.True(settings.AutoSaveEnabled);
        Assert.Equal(2, settings.AutoSaveIntervalMinutes);
        Assert.True(settings.AutoRestoreOnStartup);
        Assert.True(settings.RestoreTabOrderAndWindowPosition);
        Assert.Equal(string.Empty, settings.Language);
        Assert.False(settings.StartWithWindows);
        Assert.True(settings.ShowNotifications);
        Assert.True(settings.HotkeysEnabled);
        Assert.Equal(10, settings.HistoryKeepCount);
        Assert.Equal(2, settings.ExcludedPaths.Count);
        Assert.Equal(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads",
            settings.ExcludedPaths[0]);
        Assert.Equal(Path.GetTempPath().TrimEnd('\\'), settings.ExcludedPaths[1]);
    }

    [Fact]
    public void JsonRoundTrip_PreservesSerializedValues()
    {
        var original = new AppSettings
        {
            AutoSaveEnabled = false,
            AutoSaveIntervalMinutes = 15,
            AutoRestoreOnStartup = false,
            RestoreTabOrderAndWindowPosition = false,
            Language = "en-US",
            StartWithWindows = true,
            ShowNotifications = false,
            HotkeysEnabled = false,
            HistoryKeepCount = 4,
            ExcludedPaths = ["C:\\Temp", "D:\\Skip"]
        };

        var json = JsonSerializer.Serialize(original, new JsonSerializerOptions { WriteIndented = true });
        var restored = JsonSerializer.Deserialize<AppSettings>(json);

        Assert.NotNull(restored);
        Assert.Equal(original.AutoSaveEnabled, restored.AutoSaveEnabled);
        Assert.Equal(original.AutoSaveIntervalMinutes, restored.AutoSaveIntervalMinutes);
        Assert.Equal(original.AutoRestoreOnStartup, restored.AutoRestoreOnStartup);
        Assert.Equal(original.RestoreTabOrderAndWindowPosition, restored.RestoreTabOrderAndWindowPosition);
        Assert.Equal(original.Language, restored.Language);
        Assert.Equal(original.StartWithWindows, restored.StartWithWindows);
        Assert.Equal(original.ShowNotifications, restored.ShowNotifications);
        Assert.Equal(original.HotkeysEnabled, restored.HotkeysEnabled);
        Assert.Equal(original.HistoryKeepCount, restored.HistoryKeepCount);
        Assert.Equal(original.ExcludedPaths, restored.ExcludedPaths);
    }
}
