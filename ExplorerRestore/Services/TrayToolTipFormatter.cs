using System.Globalization;

namespace ExplorerRestore.Services;

internal static class TrayToolTipFormatter
{
    internal const int MaxLength = 127;
    private const string AppName = "Explorer Restore";

    public static string FormatEmpty() =>
        Clamp(AppName + " — " + LocalizationService.Get("active"));

    public static string FormatSaved(int windowCount, int tabCount, DateTime savedAt, DateTime now)
    {
        var time = savedAt.Date == now.Date
            ? savedAt.ToString("HH:mm", CultureInfo.InvariantCulture)
            : savedAt.ToString("dd.MM HH:mm", CultureInfo.InvariantCulture);
        return Clamp(LocalizationService.Format("traySaved", windowCount, tabCount, time));
    }

    internal static string Clamp(string text)
    {
        if (text.Length <= MaxLength) return text;
        return text[..(MaxLength - 1)] + "…";
    }
}
