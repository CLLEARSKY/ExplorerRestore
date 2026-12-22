namespace ExplorerRestore.Services;

internal static class AtomicFile
{
    public static void WriteAllText(string path, string contents)
    {
        var tempPath = CreateTempPath(path);
        try
        {
            File.WriteAllText(tempPath, contents);
            File.Move(tempPath, path, overwrite: true);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    public static async Task WriteAllTextAsync(string path, string contents)
    {
        var tempPath = CreateTempPath(path);
        try
        {
            await File.WriteAllTextAsync(tempPath, contents);
            File.Move(tempPath, path, overwrite: true);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    private static string CreateTempPath(string path)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        // Same directory so the replace stays on one volume; .tmp so *.json scans ignore it.
        return $"{path}.{Guid.NewGuid():N}.tmp";
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch { }
    }
}
