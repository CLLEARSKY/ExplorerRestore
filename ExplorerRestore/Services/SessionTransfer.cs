using System.Text.Json;

namespace ExplorerRestore.Services;

public static class SessionTransfer
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string Serialize(SavedState? state)
    {
        var prepared = PrepareForExport(state);
        return JsonSerializer.Serialize(prepared, JsonOptions);
    }

    public static SavedState Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidDataException("Session JSON is empty.");

        SavedState? state;
        try
        {
            state = JsonSerializer.Deserialize<SavedState>(json);
        }
        catch (JsonException ex)
        {
            throw new FormatException("Session file is not valid JSON.", ex);
        }

        return NormalizeImported(state);
    }

    public static void ExportToFile(SavedState? state, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        File.WriteAllText(path, Serialize(state));
    }

    public static async Task ExportToFileAsync(SavedState? state, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        await File.WriteAllTextAsync(path, Serialize(state));
    }

    public static SavedState ImportFromFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!File.Exists(path))
            throw new FileNotFoundException("Session file was not found.", path);

        return Parse(File.ReadAllText(path));
    }

    public static async Task<SavedState> ImportFromFileAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!File.Exists(path))
            throw new FileNotFoundException("Session file was not found.", path);

        return Parse(await File.ReadAllTextAsync(path));
    }

    public static bool HasExportableWindows(SavedState? state) =>
        state?.Windows != null &&
        state.Windows.Any(window => window != null && !string.IsNullOrWhiteSpace(window.Path));

    private static SavedState PrepareForExport(SavedState? state)
    {
        if (!HasExportableWindows(state))
            throw new InvalidDataException("Saved session is empty and cannot be exported.");

        return state!;
    }

    private static SavedState NormalizeImported(SavedState? state)
    {
        if (state == null)
            throw new InvalidDataException("Session JSON did not contain a saved state.");

        var windows = (state.Windows ?? [])
            .Where(window => window != null && !string.IsNullOrWhiteSpace(window.Path))
            .ToList();
        if (windows.Count == 0)
            throw new InvalidDataException("Session JSON does not contain any window entries with a path.");

        state.Windows = windows;
        if (state.SavedAt == default)
            state.SavedAt = DateTime.Now;
        return state;
    }
}
