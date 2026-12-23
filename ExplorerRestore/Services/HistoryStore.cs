using System.Text.Json;

namespace ExplorerRestore.Services;

internal static class HistoryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static List<SavedState> Load(string historyFolder)
    {
        var list = new List<SavedState>();
        try
        {
            if (!Directory.Exists(historyFolder)) return list;

            foreach (var file in Directory.GetFiles(historyFolder, "*.json"))
            {
                var state = TryRead(file);
                if (state != null) list.Add(state);
            }
        }
        catch { }

        return list
            .OrderByDescending(state => state.IsPinned)
            .ThenByDescending(state => state.SavedAt)
            .ToList();
    }

    public static void Cleanup(string historyFolder, int keepCount)
    {
        try
        {
            if (!Directory.Exists(historyFolder)) return;

            var unpinned = new List<SavedState>();
            foreach (var file in Directory.GetFiles(historyFolder, "*.json"))
            {
                var state = TryRead(file);
                if (state == null || state.IsPinned) continue;
                unpinned.Add(state);
            }

            foreach (var state in unpinned.OrderByDescending(item => item.SavedAt).Skip(keepCount))
            {
                try
                {
                    if (!string.IsNullOrEmpty(state.FilePath))
                        File.Delete(state.FilePath);
                }
                catch { }
            }
        }
        catch { }
    }

    public static void SetPinned(string historyFolder, SavedState target, bool isPinned)
    {
        try
        {
            var file = FindFile(historyFolder, target);
            if (file == null) return;

            var state = TryRead(file);
            if (state == null) return;

            state.IsPinned = isPinned;
            File.WriteAllText(file, JsonSerializer.Serialize(state, JsonOptions));
            target.IsPinned = isPinned;
            target.FilePath = file;
        }
        catch { }
    }

    public static bool Rename(string historyFolder, SavedState target, string? label)
    {
        try
        {
            var file = FindFile(historyFolder, target);
            if (file == null) return false;

            var state = TryRead(file);
            if (state == null) return false;

            state.Label = label;
            File.WriteAllText(file, JsonSerializer.Serialize(state, JsonOptions));
            target.Label = label;
            target.FilePath = file;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string? FindFile(string historyFolder, SavedState target)
    {
        if (!string.IsNullOrWhiteSpace(target.FilePath) && File.Exists(target.FilePath))
            return target.FilePath;

        if (!Directory.Exists(historyFolder)) return null;

        foreach (var file in Directory.GetFiles(historyFolder, "*.json"))
        {
            var state = TryRead(file);
            if (state != null && state.SavedAt == target.SavedAt)
                return file;
        }

        return null;
    }

    private static SavedState? TryRead(string file)
    {
        try
        {
            var json = File.ReadAllText(file);
            var state = JsonSerializer.Deserialize<SavedState>(json);
            if (state == null) return null;
            state.FilePath = file;
            return state;
        }
        catch
        {
            return null;
        }
    }
}
