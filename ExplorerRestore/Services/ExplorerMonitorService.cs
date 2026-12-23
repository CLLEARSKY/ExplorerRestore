using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExplorerRestore.Services;

public class ExplorerWindowInfo
{
    public string Path { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public long Hwnd { get; set; }
    public int WindowGroupId { get; set; }
    public int TabIndex { get; set; }
    public int WindowLeft { get; set; }
    public int WindowTop { get; set; }
    public int WindowWidth { get; set; }
    public int WindowHeight { get; set; }
    public bool IsMaximized { get; set; }
}

public class SavedState
{
    public DateTime SavedAt { get; set; }
    public string? Label { get; set; }
    [JsonIgnore]
    public string? FilePath { get; set; }
    public List<ExplorerWindowInfo> Windows { get; set; } = new();
}

public class ExplorerMonitorService
{
    private readonly string _stateFilePath;
    private readonly string _historyFolder;
    private readonly AppSettings _settings;

    internal const int MaxHistoryLabelLength = 100;

    public ExplorerMonitorService(AppSettings settings)
    {
        _settings = settings;
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folder = Path.Combine(appData, "ExplorerRestore");
        Directory.CreateDirectory(folder);
        _stateFilePath = Path.Combine(folder, "state.json");
        _historyFolder = Path.Combine(folder, "history");
        Directory.CreateDirectory(_historyFolder);
    }

    internal ExplorerMonitorService(AppSettings settings, string historyFolder)
    {
        _settings = settings;
        _historyFolder = historyFolder;
        Directory.CreateDirectory(_historyFolder);
        _stateFilePath = Path.Combine(historyFolder, "state.json");
    }

    public SavedState? LastSavedState { get; private set; }

    public List<ExplorerWindowInfo> GetOpenExplorerWindows()
    {
        var result = new List<ExplorerWindowInfo>();
        var groupIds = new Dictionary<IntPtr, int>();
        var tabIndexes = new Dictionary<int, int>();
        var placements = new Dictionary<IntPtr, ExplorerWindowPlacement>();
        var nextGroupId = 0;

        try
        {
            foreach (var shellWindow in ExplorerWindowAutomation.GetOpenWindows())
            {
                if (IsExcluded(shellWindow.Path)) continue;

                if (!groupIds.TryGetValue(shellWindow.Hwnd, out var groupId))
                {
                    groupId = ++nextGroupId;
                    groupIds.Add(shellWindow.Hwnd, groupId);
                }

                tabIndexes.TryGetValue(groupId, out var tabIndex);
                var window = new ExplorerWindowInfo
                {
                    Path = shellWindow.Path,
                    Title = shellWindow.Title,
                    Hwnd = shellWindow.Hwnd.ToInt64(),
                    WindowGroupId = groupId,
                    TabIndex = tabIndex
                };
                tabIndexes[groupId] = tabIndex + 1;

                if (!placements.TryGetValue(shellWindow.Hwnd, out var placement) &&
                    ExplorerWindowAutomation.TryGetPlacement(shellWindow.Hwnd, out placement))
                    placements.Add(shellWindow.Hwnd, placement);

                if (placements.TryGetValue(shellWindow.Hwnd, out placement))
                {
                    window.WindowLeft = placement.Left;
                    window.WindowTop = placement.Top;
                    window.WindowWidth = placement.Width;
                    window.WindowHeight = placement.Height;
                    window.IsMaximized = placement.IsMaximized;
                }

                result.Add(window);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ExplorerMonitor] Error reading Explorer windows: {ex.Message}");
        }

        return result;
    }

    private bool IsExcluded(string path)
    {
        foreach (var excl in _settings.ExcludedPaths)
        {
            if (path.StartsWith(excl, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public async Task SaveCurrentStateAsync()
    {
        var windows = GetOpenExplorerWindows();
        var state = new SavedState
        {
            SavedAt = DateTime.Now,
            Windows = windows
        };

        var json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(_stateFilePath, json);

        // Сохраняем в историю
        var historyFile = Path.Combine(_historyFolder, $"{DateTime.Now:yyyyMMdd_HHmmss}.json");
        await File.WriteAllTextAsync(historyFile, json);

        CleanupHistory();

        LastSavedState = state;
        Debug.WriteLine($"[ExplorerMonitor] Saved {windows.Count} items");
    }

    private void CleanupHistory()
    {
        try
        {
            var files = Directory.GetFiles(_historyFolder, "*.json")
                .OrderByDescending(f => f)
                .Skip(_settings.HistoryKeepCount)
                .ToList();
            foreach (var f in files) File.Delete(f);
        }
        catch { }
    }

    public List<SavedState> GetHistory()
    {
        var list = new List<SavedState>();
        try
        {
            var files = Directory.GetFiles(_historyFolder, "*.json").OrderByDescending(f => f);
            foreach (var f in files)
            {
                try
                {
                    var json = File.ReadAllText(f);
                    var state = JsonSerializer.Deserialize<SavedState>(json);
                    if (state != null)
                    {
                        state.FilePath = f;
                        list.Add(state);
                    }
                }
                catch { }
            }
        }
        catch { }
        return list;
    }

    public bool RenameHistory(SavedState state, string? label)
    {
        try
        {
            var path = FindHistoryFile(state);
            if (path == null) return false;

            SavedState? loaded;
            try
            {
                loaded = JsonSerializer.Deserialize<SavedState>(File.ReadAllText(path));
            }
            catch
            {
                return false;
            }
            if (loaded == null) return false;

            var normalized = NormalizeHistoryLabel(label);
            loaded.Label = normalized;
            File.WriteAllText(path, JsonSerializer.Serialize(loaded, new JsonSerializerOptions { WriteIndented = true }));

            state.Label = normalized;
            state.FilePath = path;
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ExplorerMonitor] History rename error: {ex.Message}");
            return false;
        }
    }

    internal static string? NormalizeHistoryLabel(string? label)
    {
        if (string.IsNullOrWhiteSpace(label)) return null;
        var trimmed = label.Trim();
        if (trimmed.Length > MaxHistoryLabelLength)
            trimmed = trimmed[..MaxHistoryLabelLength].TrimEnd();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private string? FindHistoryFile(SavedState state)
    {
        if (!string.IsNullOrWhiteSpace(state.FilePath) && File.Exists(state.FilePath))
            return state.FilePath;

        try
        {
            foreach (var file in Directory.GetFiles(_historyFolder, "*.json"))
            {
                try
                {
                    var candidate = JsonSerializer.Deserialize<SavedState>(File.ReadAllText(file));
                    if (candidate != null && candidate.SavedAt == state.SavedAt)
                        return file;
                }
                catch { }
            }
        }
        catch { }

        return null;
    }

    public void DeleteHistory(SavedState state)
    {
        try
        {
            foreach (var file in Directory.GetFiles(_historyFolder, "*.json"))
            {
                var json = File.ReadAllText(file);
                var candidate = JsonSerializer.Deserialize<SavedState>(json);
                if (candidate != null && candidate.SavedAt == state.SavedAt)
                {
                    File.Delete(file);
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ExplorerMonitor] History delete error: {ex.Message}");
        }
    }

    public void RestoreWindow(string path)
    {
        if (!Directory.Exists(path) && !File.Exists(path)) return;
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/n, \"{path}\"",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ExplorerMonitor] Restore window error: {ex.Message}");
        }
    }

    public async Task<SavedState?> LoadLastStateAsync()
    {
        if (!File.Exists(_stateFilePath)) return null;
        try
        {
            var json = await File.ReadAllTextAsync(_stateFilePath);
            LastSavedState = JsonSerializer.Deserialize<SavedState>(json);
            return LastSavedState;
        }
        catch { return null; }
    }

    public async Task RestoreHistoryAsync(SavedState state)
    {
        var expectedGroups = GetSavedFolderGroups(state);
        var openWindows = ExplorerWindowAutomation.GetOpenWindows();
        var exactWindowHandles = new HashSet<IntPtr>();
        foreach (var expectedGroup in expectedGroups)
        {
            var match = openWindows
                .GroupBy(window => window.Hwnd)
                .FirstOrDefault(group => !exactWindowHandles.Contains(group.Key) &&
                    FolderGroupMatches(
                        expectedGroup.Select(NormalizeFolderPath).ToList(),
                        group.Select(window => NormalizeFolderPath(window.Path)).ToList(),
                        _settings.RestoreTabOrderAndWindowPosition));
            if (match != null)
                exactWindowHandles.Add(match.Key);
        }

        var staleHandles = openWindows.Select(window => window.Hwnd)
            .Distinct()
            .Where(hwnd => !exactWindowHandles.Contains(hwnd))
            .ToHashSet();
        foreach (var hwnd in staleHandles)
        {
            if (!PostMessage(hwnd, WindowMessageClose, IntPtr.Zero, IntPtr.Zero))
                throw new Win32Exception(Marshal.GetLastWin32Error(), $"Could not close Explorer window {hwnd} before restoring history.");
        }

        for (var attempt = 0; staleHandles.Count > 0 && attempt < 40; attempt++)
        {
            await Task.Delay(250);
            var remainingHandles = ExplorerWindowAutomation.GetOpenWindows()
                .Select(window => window.Hwnd)
                .ToHashSet();
            staleHandles.IntersectWith(remainingHandles);
            if (staleHandles.Count == 0) break;
        }

        if (staleHandles.Count > 0)
            throw new InvalidOperationException("Some Explorer windows could not be closed; history was not restored to avoid duplicates.");

        await RestoreWindowsAsync(state, restoreDuplicatePaths: true);
        if (!await WaitForSavedStructureAsync(expectedGroups, _settings.RestoreTabOrderAndWindowPosition))
            throw new InvalidOperationException("Explorer did not reproduce the saved window and tab groups. See Debug Output for details.");
    }

    public Task RestoreWindowsAsync(SavedState? state = null) =>
        RestoreWindowsAsync(state, restoreDuplicatePaths: false);

    private async Task RestoreWindowsAsync(SavedState? state, bool restoreDuplicatePaths)
    {
        state ??= LastSavedState;
        if (state == null || state.Windows.Count == 0) return;

        var openWindows = ExplorerWindowAutomation.GetOpenWindows();
        var groups = GetStateWindowGroups(state);

        foreach (var group in groups)
        {
            var savedTabs = _settings.RestoreTabOrderAndWindowPosition
                ? group.OrderBy(item => item.TabIndex).ToList()
                : group;
            var paths = new List<string>();
            foreach (var path in savedTabs.Select(item => item.Path))
            {
                if (string.IsNullOrWhiteSpace(path)) continue;
                try
                {
                    if (!Directory.Exists(path) && !File.Exists(path))
                        Directory.CreateDirectory(path);
                    if (Directory.Exists(path) || File.Exists(path))
                        paths.Add(path);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[ExplorerMonitor] Could not create missing saved folder '{path}': {ex.Message}");
                }
            }
            if (paths.Count == 0) continue;

            try
            {
                var expectedPathSet = paths
                    .Select(NormalizeFolderPath)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                var existingGroup = openWindows
                    .GroupBy(window => window.Hwnd)
                    .Where(windowGroup => windowGroup.All(window => expectedPathSet.Contains(NormalizeFolderPath(window.Path))))
                    .OrderByDescending(windowGroup => windowGroup.Count(window => expectedPathSet.Contains(NormalizeFolderPath(window.Path))))
                    .FirstOrDefault();
                var existingGroupWindow = existingGroup?.FirstOrDefault() ?? default;
                var availablePathCounts = (existingGroup?.AsEnumerable() ?? Enumerable.Empty<ExplorerShellWindow>())
                    .GroupBy(window => NormalizeFolderPath(window.Path), StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
                var pendingPaths = new List<string>();
                foreach (var path in paths)
                {
                    var normalizedPath = NormalizeFolderPath(path);
                    if (availablePathCounts.TryGetValue(normalizedPath, out var count) && count > 0)
                    {
                        availablePathCounts[normalizedPath] = count - 1;
                        continue;
                    }

                    var alreadyOpen = openWindows.Any(window =>
                        string.Equals(NormalizeFolderPath(window.Path), normalizedPath, StringComparison.OrdinalIgnoreCase));
                    if (restoreDuplicatePaths || !alreadyOpen)
                        pendingPaths.Add(path);
                }

                var windowInfo = savedTabs[0];
                if (pendingPaths.Count == 0 && existingGroupWindow.Hwnd == IntPtr.Zero)
                {
                    Debug.WriteLine("[ExplorerMonitor] Saved paths are open, but no matching Explorer window was found.");
                    continue;
                }

                IntPtr hwnd;
                if (existingGroupWindow.Hwnd != IntPtr.Zero)
                {
                    hwnd = existingGroupWindow.Hwnd;
                }
                else
                {
                    var existingHandles = openWindows.Select(window => window.Hwnd).ToHashSet();
                    ExplorerWindowAutomation.StartWindow(pendingPaths[0]);

                    hwnd = await ExplorerWindowAutomation.WaitForNewWindowAsync(pendingPaths[0], existingHandles);
                    if (hwnd == IntPtr.Zero)
                    {
                        Debug.WriteLine($"[ExplorerMonitor] Could not locate Explorer window for '{pendingPaths[0]}'.");
                        OpenRemainingPathsInSeparateWindows(pendingPaths, 1);
                        continue;
                    }

                    openWindows.Add(new ExplorerShellWindow(hwnd, GetFolderPath(pendingPaths[0]), Path.GetFileName(pendingPaths[0])));
                    pendingPaths.RemoveAt(0);
                }

                if (_settings.RestoreTabOrderAndWindowPosition)
                {
                    ExplorerWindowAutomation.ApplyPlacement(hwnd, new ExplorerWindowPlacement(
                        windowInfo.WindowLeft,
                        windowInfo.WindowTop,
                        windowInfo.WindowWidth,
                        windowInfo.WindowHeight,
                        windowInfo.IsMaximized));
                }
                if (pendingPaths.Count == 0)
                {
                    Debug.WriteLine("[ExplorerMonitor] Skipping restore group; all saved paths are already open.");
                    continue;
                }
                if (Environment.OSVersion.Version.Build < 22000)
                {
                    Debug.WriteLine("[ExplorerMonitor] Explorer tabs require Windows 11; opening remaining paths in separate windows.");
                    OpenRemainingPathsInSeparateWindows(pendingPaths, 0);
                    continue;
                }

                var nextPathIndex = 0;
                for (; nextPathIndex < pendingPaths.Count; nextPathIndex++)
                {
                    if (!await ExplorerWindowAutomation.OpenTabAsync(hwnd, pendingPaths[nextPathIndex]))
                        break;
                    openWindows.Add(new ExplorerShellWindow(hwnd, GetFolderPath(pendingPaths[nextPathIndex]), Path.GetFileName(pendingPaths[nextPathIndex])));
                }

                if (nextPathIndex < pendingPaths.Count)
                {
                    Debug.WriteLine("[ExplorerMonitor] Tab automation did not complete; opening remaining paths in separate windows.");
                    OpenRemainingPathsInSeparateWindows(pendingPaths, nextPathIndex);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ExplorerMonitor] Restore error: {ex.Message}");
            }
        }
    }

    private static string GetFolderPath(string path) =>
        File.Exists(path) && !Directory.Exists(path)
            ? Path.GetDirectoryName(Path.GetFullPath(path)) ?? path
            : path;

    private List<List<string>> GetSavedFolderGroups(SavedState state) => GetStateWindowGroups(state)
        .Select(group =>
        {
            IEnumerable<ExplorerWindowInfo> tabs = _settings.RestoreTabOrderAndWindowPosition
                ? group.OrderBy(item => item.TabIndex)
                : group;
            return tabs.Select(item => NormalizeFolderPath(item.Path))
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .ToList();
        })
        .ToList();

    internal static List<List<ExplorerWindowInfo>> GetStateWindowGroups(SavedState state) => state.Windows
        .Select((window, index) => new
        {
            Window = window,
            GroupKey = window.WindowGroupId > 0
                ? (1L, (long)window.WindowGroupId)
                : window.Hwnd != 0
                    ? (2L, window.Hwnd)
                    : (3L, (long)index + 1)
        })
        .GroupBy(item => item.GroupKey)
        .Select(group => group.Select(item => item.Window).ToList())
        .ToList();

    private static string NormalizeFolderPath(string path)
    {
        var folderPath = GetFolderPath(path);
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(folderPath));
        }
        catch
        {
            return Path.TrimEndingDirectorySeparator(folderPath);
        }
    }

    private async Task<bool> WaitForSavedStructureAsync(List<List<string>> expectedGroups, bool preserveTabOrder)
    {
        for (var attempt = 0; attempt < 60; attempt++)
        {
            var actualGroups = ExplorerWindowAutomation.GetOpenWindows()
                .GroupBy(window => window.Hwnd)
                .Select(group => group.Select(window => NormalizeFolderPath(window.Path)).ToList())
                .ToList();
            if (FolderGroupsMatch(expectedGroups, actualGroups, preserveTabOrder)) return true;
            await Task.Delay(250);
        }

        return false;
    }

    private static bool FolderGroupsMatch(List<List<string>> expected, List<List<string>> actual, bool preserveTabOrder)
    {
        if (expected.Count != actual.Count) return false;
        var unmatched = actual.ToList();
        foreach (var expectedGroup in expected)
        {
            var matchIndex = unmatched.FindIndex(group =>
                FolderGroupMatches(expectedGroup, group, preserveTabOrder));
            if (matchIndex < 0) return false;
            unmatched.RemoveAt(matchIndex);
        }

        return true;
    }

    private static bool FolderGroupMatches(IReadOnlyList<string> expected, IReadOnlyList<string> actual, bool preserveTabOrder)
    {
        if (expected.Count != actual.Count) return false;
        if (preserveTabOrder)
            return actual.SequenceEqual(expected, StringComparer.OrdinalIgnoreCase);

        return actual.OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .SequenceEqual(expected.OrderBy(path => path, StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
    }

    private void OpenRemainingPathsInSeparateWindows(IReadOnlyList<string> paths, int startIndex)
    {
        for (var index = startIndex; index < paths.Count; index++)
            RestoreWindow(paths[index]);
    }

    private const uint WindowMessageClose = 0x0010;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);
}