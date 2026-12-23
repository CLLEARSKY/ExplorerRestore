namespace ExplorerRestore.Services;

internal static class RecentHistoryMenu
{
    public const int MaxSnapshots = 5;

    public static List<SavedState> SelectRecent(IEnumerable<SavedState> history) =>
        history.Where(state => state.Windows.Count > 0).Take(MaxSnapshots).ToList();

    public static string FormatLabel(SavedState state)
    {
        var windows = CountWindows(state);
        return $"{state.SavedAt:dd.MM.yyyy HH:mm} — {LocalizationService.Format("windowTabs", windows, state.Windows.Count)}";
    }

    internal static int CountWindows(SavedState state) => state.Windows
        .Select((window, index) => window.WindowGroupId > 0
            ? (1L, (long)window.WindowGroupId)
            : window.Hwnd != 0
                ? (2L, window.Hwnd)
                : (3L, (long)index + 1))
        .Distinct()
        .Count();
}
