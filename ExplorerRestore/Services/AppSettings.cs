using System.Diagnostics;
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
                var settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                settings.Normalize();
                return settings;
            }
        }
        catch { }
        return new AppSettings();
    }

    public bool Save()
    {
        var tempPath = SettingsPath + ".tmp";
        try
        {
            Normalize();
            var dir = Path.GetDirectoryName(SettingsPath)!;
            Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, SettingsPath, overwrite: true);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[AppSettings] Save failed: " + ex.Message);
            try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
            return false;
        }
    }

    private void Normalize()
    {
        AutoSaveIntervalMinutes = Math.Clamp(AutoSaveIntervalMinutes, 1, 1440);
        HistoryKeepCount = Math.Clamp(HistoryKeepCount, 1, 100);
        Language ??= string.Empty;
        ExcludedPaths = (ExcludedPaths ?? new List<string>())
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(NormalizeExcludedPath)
            .Where(path => path.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string NormalizeExcludedPath(string path)
    {
        path = path.Trim();
        // Keep drive roots such as C:\ instead of trimming them to C:
        if (path.Length == 3 && path[1] == ':' && path[2] == '\\')
            return path;
        return path.TrimEnd('\\');
    }
}
