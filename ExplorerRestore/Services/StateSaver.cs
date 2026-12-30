using System.Text.Json;

namespace ExplorerRestore.Services;

public class StateSaver
{
    string file;

    public StateSaver()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ExplorerRestore");
        Directory.CreateDirectory(dir);
        file = Path.Combine(dir, "state.json");
    }

    public void Save(List<string> folders)
    {
        var json = JsonSerializer.Serialize(folders);
        File.WriteAllText(file, json);
    }

    public List<string> Load()
    {
        if (!File.Exists(file)) return new();

        try
        {
            var json = File.ReadAllText(file);
            return JsonSerializer.Deserialize<List<string>>(json) ?? new();
        }
        catch
        {
            return new();
        }
    }
}
