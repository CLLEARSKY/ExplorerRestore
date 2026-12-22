using ExplorerRestore.Services;

namespace ExplorerRestore;

internal static class SessionSummary
{
    internal static string FormatSessionSummary(IReadOnlyList<List<ExplorerWindowInfo>> groups)
    {
        var lines = groups.Take(6).Select((group, index) =>
        {
            var ordered = group.OrderBy(window => window.TabIndex).ToList();
            var tabs = string.Join(", ", ordered.Select(window => Path.GetFileName(window.Path)).Take(3));
            if (ordered.Count > 3)
                tabs += " (+" + (ordered.Count - 3) + ")";
            return LocalizationService.Format("windowLine", index + 1, tabs);
        }).ToList();

        if (groups.Count > 6)
            lines.Add(LocalizationService.Format("moreWindows", groups.Count - 6));

        return string.Join(Environment.NewLine, lines);
    }
}
