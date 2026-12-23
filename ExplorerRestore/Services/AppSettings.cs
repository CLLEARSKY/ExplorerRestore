using System.Text.Json;

namespace ExplorerRestore.Services;

public class AppSettings
{
    public bool AutoSaveEnabled { get; set; } = true;
    public int AutoSaveIntervalMinutes { get; set; } = 2;

    public bool AutoRestoreOnStartup { get; set; } = true;

    public bool RestoreTabOrderAndWindowPosition { get; set; } = true;

    public string Language { get; set; } = string.Empty;

    public bool StartWithWindows { get; set; } = false;

    public bool ShowNotifications { get; set; } = true;

    public bool HotkeysEnabled { get; set; } = true;

    public int HistoryKeepCount { get; set; } = 10;

    public List<string> ExcludedPaths { get; set; } = new()
    {
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + "\\Downloads",
        Path.GetTempPath().TrimEnd('\\')
    };

    public static string? NormalizeExcludedPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        var value = path.Trim();
        while (value.Length > 1 && (value[^1] == '\\' || value[^1] == '/'))
        {
            // Keep drive roots such as C:\ or C:/
            if (value.Length == 3 && char.IsLetter(value[0]) && value[1] == ':')
                break;
            value = value[..^1];
        }

        return value.Length == 0 ? null : value;
    }

    public bool AddExcludedPath(string? path)
    {
        var normalized = NormalizeExcludedPath(path);
        if (normalized is null)
            return false;

        if (ExcludedPaths.Any(existing =>
            string.Equals(NormalizeExcludedPath(existing), normalized, StringComparison.OrdinalIgnoreCase)))
            return false;

        ExcludedPaths.Add(normalized);
        return true;
    }

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ExplorerRestore", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch { }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            var dir = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
        }
        catch { }
    }
}
