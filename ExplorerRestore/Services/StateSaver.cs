using System.Text.Json;

namespace ExplorerRestore.Services;

public class StateSaver
{
    string file;
    DateTime? lastSave;

    public StateSaver()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ExplorerRestore");
        Directory.CreateDirectory(dir);
        file = Path.Combine(dir, "state.json");
    }

    public void Save(List<string> folders)
    {
        lastSave = DateTime.Now;
        var data = new { SavedAt = lastSave, Folders = folders };
        var json = JsonSerializer.Serialize(data);
        File.WriteAllText(file, json);
    }

    public List<string> Load()
    {
        if (!File.Exists(file)) return new();

        try
        {
            var json = File.ReadAllText(file);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.TryGetProperty("SavedAt", out var savedAt))
                lastSave = savedAt.GetDateTime();

            if (root.TryGetProperty("Folders", out var folders))
                return JsonSerializer.Deserialize<List<string>>(folders.GetRawText()) ?? new();

            // old format fallback
            return JsonSerializer.Deserialize<List<string>>(json) ?? new();
        }
        catch
        {
            return new();
        }
    }

    public DateTime? GetLastSaveTime() => lastSave;
}
