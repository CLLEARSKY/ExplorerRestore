using System.Diagnostics;
using System.Text.Json;
using ExplorerRestore.Services;
using Xunit;

namespace ExplorerRestore.Tests;

public class HistoryCleanupTests : IDisposable
{
    private readonly string _dataFolder;
    private readonly string _historyFolder;
    private readonly AppSettings _settings;
    private readonly ExplorerMonitorService _monitor;

    public HistoryCleanupTests()
    {
        _dataFolder = Path.Combine(Path.GetTempPath(), "ExplorerRestoreTests", Guid.NewGuid().ToString("N"));
        _historyFolder = Path.Combine(_dataFolder, "history");
        _settings = new AppSettings { HistoryKeepCount = 10 };
        _monitor = new ExplorerMonitorService(_settings, _dataFolder);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_historyFolder))
            {
                foreach (var file in Directory.GetFiles(_historyFolder))
                    TryClearImmutable(file);
            }
            if (Directory.Exists(_dataFolder))
                Directory.Delete(_dataFolder, recursive: true);
        }
        catch { }
    }

    [Fact]
    public void GetHistory_SortsByOrdinalFilenameDescending()
    {
        WriteHistory("b.json", "b");
        WriteHistory("A.json", "A");
        WriteHistory("a.json", "a");
        WriteHistory("20260101_120000.json", "old");
        WriteHistory("20260102_120000.json", "new");

        var actual = _monitor.GetHistory().Select(state => state.Windows[0].Path).ToList();
        Assert.Equal(new[] { "b", "a", "A", "new", "old" }, actual);
    }

    [Fact]
    public void CleanupHistory_KeepsNewestFilesByOrdinalFilename()
    {
        _settings.HistoryKeepCount = 2;
        WriteHistory("b.json", "b");
        WriteHistory("A.json", "A");
        WriteHistory("a.json", "a");
        WriteHistory("20260102_120000.json", "new");

        _monitor.CleanupHistory();

        var remaining = Directory.GetFiles(_historyFolder, "*.json")
            .Select(Path.GetFileName)
            .OrderByDescending(name => name, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(new[] { "b.json", "a.json" }, remaining);
        Assert.Equal(new[] { "b", "a" }, _monitor.GetHistory().Select(state => state.Windows[0].Path));
    }

    [Fact]
    public void CleanupHistory_ContinuesWhenOneExcessFileCannotBeDeleted()
    {
        _settings.HistoryKeepCount = 2;
        WriteHistory("20260104_120000.json", "keep-newest");
        WriteHistory("20260103_120000.json", "keep-next");
        var locked = WriteHistory("20260102_120000.json", "locked");
        var older = WriteHistory("20260101_120000.json", "older");

        if (!OperatingSystem.IsLinux())
            return;

        SetImmutable(locked);
        try
        {
            Assert.ThrowsAny<Exception>(() => File.Delete(locked));

            _monitor.CleanupHistory();

            Assert.True(File.Exists(Path.Combine(_historyFolder, "20260104_120000.json")));
            Assert.True(File.Exists(Path.Combine(_historyFolder, "20260103_120000.json")));
            Assert.True(File.Exists(locked));
            Assert.False(File.Exists(older));
        }
        finally
        {
            TryClearImmutable(locked);
        }
    }

    [Fact]
    public void CleanupHistory_PrunesDownToReducedHistoryKeepCount()
    {
        _settings.HistoryKeepCount = 5;
        WriteHistory("20260101_120000.json", "1");
        WriteHistory("20260102_120000.json", "2");
        WriteHistory("20260103_120000.json", "3");
        WriteHistory("20260104_120000.json", "4");
        WriteHistory("20260105_120000.json", "5");

        _settings.HistoryKeepCount = 2;
        _monitor.CleanupHistory();

        var remaining = Directory.GetFiles(_historyFolder, "*.json")
            .Select(Path.GetFileName)
            .OrderByDescending(name => name, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(new[] { "20260105_120000.json", "20260104_120000.json" }, remaining);
        Assert.Equal(new[] { "5", "4" }, _monitor.GetHistory().Select(state => state.Windows[0].Path));
    }

    private string WriteHistory(string fileName, string marker)
    {
        var path = Path.Combine(_historyFolder, fileName);
        var state = new SavedState
        {
            SavedAt = DateTime.UnixEpoch,
            Windows = { new ExplorerWindowInfo { Path = marker } }
        };
        File.WriteAllText(path, JsonSerializer.Serialize(state));
        return path;
    }

    private static void SetImmutable(string path)
    {
        RunChattr("+i", path);
    }

    private static void TryClearImmutable(string path)
    {
        try { RunChattr("-i", path); }
        catch { }
    }

    private static void RunChattr(string flag, string path)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "sudo",
            ArgumentList = { "-n", "chattr", flag, path },
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start chattr.");
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"chattr {flag} failed: {process.StandardError.ReadToEnd()}");
    }
}
