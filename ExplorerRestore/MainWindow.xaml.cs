using ExplorerRestore.Services;
using Microsoft.UI.Xaml;

namespace ExplorerRestore;

public sealed partial class MainWindow : Window
{
    private readonly ExplorerMonitorService _monitor = new(AppSettings.Load());

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void SaveState_Click(object sender, RoutedEventArgs e)
    {
        await _monitor.SaveCurrentStateAsync();
        var count = _monitor.LastSavedState?.Windows.Count ?? 0;
        StatusText.Text = $"Saved {count} Explorer tab(s).";
    }

    private async void RestoreState_Click(object sender, RoutedEventArgs e)
    {
        var state = await _monitor.LoadLastStateAsync();
        await _monitor.RestoreWindowsAsync(state);
        StatusText.Text = state == null
            ? "No saved Explorer state was found."
            : $"Restore requested for {state.Windows.Count} saved tab(s).";
    }
}
