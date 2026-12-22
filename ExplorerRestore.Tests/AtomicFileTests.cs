using ExplorerRestore.Services;

namespace ExplorerRestore.Tests;

public class AtomicFileTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "ExplorerRestore.AtomicFileTests", Guid.NewGuid().ToString("N"));

    public AtomicFileTests()
    {
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); }
        catch { }
    }

    [Fact]
    public void WriteAllText_CreatesMissingParentDirectoriesAndNewFile()
    {
        var path = Path.Combine(_root, "missing", "nested", "settings.json");

        AtomicFile.WriteAllText(path, """{"ok":true}""");

        Assert.Equal("""{"ok":true}""", File.ReadAllText(path));
        AssertNoTempFiles(Path.GetDirectoryName(path)!);
    }

    [Fact]
    public async Task WriteAllTextAsync_CreatesMissingParentDirectoriesAndNewFile()
    {
        var path = Path.Combine(_root, "missing-async", "state.json");

        await AtomicFile.WriteAllTextAsync(path, """{"saved":1}""");

        Assert.Equal("""{"saved":1}""", File.ReadAllText(path));
        AssertNoTempFiles(Path.GetDirectoryName(path)!);
    }

    [Fact]
    public void WriteAllText_OverwritesExistingFileWithoutLeavingTempFiles()
    {
        var path = Path.Combine(_root, "settings.json");
        File.WriteAllText(path, "old");

        AtomicFile.WriteAllText(path, "new");

        Assert.Equal("new", File.ReadAllText(path));
        AssertNoTempFiles(_root);
    }

    [Fact]
    public async Task WriteAllTextAsync_OverwritesExistingFileWithoutLeavingTempFiles()
    {
        var path = Path.Combine(_root, "state.json");
        File.WriteAllText(path, "old");

        await AtomicFile.WriteAllTextAsync(path, "new");

        Assert.Equal("new", File.ReadAllText(path));
        AssertNoTempFiles(_root);
    }

    [Fact]
    public void WriteAllText_RepeatedWritesReplaceContents()
    {
        var path = Path.Combine(_root, "history.json");

        for (var i = 0; i < 20; i++)
            AtomicFile.WriteAllText(path, $"value-{i}");

        Assert.Equal("value-19", File.ReadAllText(path));
        AssertNoTempFiles(_root);
    }

    [Fact]
    public async Task WriteAllTextAsync_ConcurrentWritesDoNotCollide()
    {
        var path = Path.Combine(_root, "state.json");
        File.WriteAllText(path, "seed");

        var writes = Enumerable.Range(0, 32)
            .Select(i => AtomicFile.WriteAllTextAsync(path, $"concurrent-{i}"))
            .ToArray();
        await Task.WhenAll(writes);

        var contents = File.ReadAllText(path);
        Assert.StartsWith("concurrent-", contents);
        AssertNoTempFiles(_root);
    }

    [Fact]
    public void WriteAllText_ConcurrentWritesDoNotCollide()
    {
        var path = Path.Combine(_root, "settings.json");
        File.WriteAllText(path, "seed");

        Parallel.For(0, 32, i => AtomicFile.WriteAllText(path, $"concurrent-{i}"));

        var contents = File.ReadAllText(path);
        Assert.StartsWith("concurrent-", contents);
        AssertNoTempFiles(_root);
    }

    [Fact]
    public void WriteAllText_WhenTargetIsDirectory_CleansUpTempFileAndLeavesTargetIntact()
    {
        var path = Path.Combine(_root, "state.json");
        Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, "keep.txt"), "keep");

        Assert.ThrowsAny<Exception>(() => AtomicFile.WriteAllText(path, "payload"));

        Assert.True(Directory.Exists(path));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(path, "keep.txt")));
        AssertNoTempFiles(_root);
    }

    [Fact]
    public async Task WriteAllTextAsync_WhenTargetIsDirectory_CleansUpTempFileAndLeavesTargetIntact()
    {
        var path = Path.Combine(_root, "history.json");
        Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, "keep.txt"), "keep");

        await Assert.ThrowsAnyAsync<Exception>(() => AtomicFile.WriteAllTextAsync(path, "payload"));

        Assert.True(Directory.Exists(path));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(path, "keep.txt")));
        AssertNoTempFiles(_root);
    }

    private static void AssertNoTempFiles(string directory)
    {
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
    }
}
