using System.Globalization;

namespace ExplorerRestore.Services;

internal static class LastSavedFormatter
{
    public static string FormatLastSaved(DateTime savedAt, DateTime now)
    {
        if (savedAt == default) return "—";
        if (savedAt.Date == now.Date) return savedAt.ToString("HH:mm", CultureInfo.InvariantCulture);
        if (savedAt.Year == now.Year) return savedAt.ToString("dd.MM HH:mm", CultureInfo.InvariantCulture);
        return savedAt.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
    }
}
