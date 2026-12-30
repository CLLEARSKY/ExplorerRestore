using ExplorerRestore.Services;
using H.NotifyIcon;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ExplorerRestore;

public sealed partial class MainWindow : Window
{
    ExplorerMonitor monitor = new();
    StateSaver saver = new();

    public MainWindow()
    {
        this.InitializeComponent();

        // show window on start so UI is visible
        this.AppWindow.Resize(new Windows.Graphics.SizeInt32(760, 680));
        this.Activate();

        SetupTray();
        SaveCurrent();
        UpdateStatus();
    }

    void SetupTray()
    {
        var menu = new MenuFlyout();

        var showItem = new MenuFlyoutItem { Text = "Показать" };
        showItem.Click += (s, e) => { this.AppWindow.Show(); UpdateStatus(); };

        var saveItem = new MenuFlyoutItem { Text = "Сохранить" };
        saveItem.Click += (s, e) => SaveNow_Click(s, e);

        var restoreItem = new MenuFlyoutItem { Text = "Восстановить" };
        restoreItem.Click += (s, e) => RestoreNow_Click(s, e);

        var exitItem = new MenuFlyoutItem { Text = "Выход" };
        exitItem.Click += (s, e) => Application.Current.Exit();

        menu.Items.Add(showItem);
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(saveItem);
        menu.Items.Add(restoreItem);
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(exitItem);

        TrayIcon.ContextFlyout = menu;
        TrayIcon.ForceCreate();
    }

    void SaveCurrent()
    {
        var folders = monitor.GetOpenFolders();
        saver.Save(folders);
        UpdateStatus();
    }

    void UpdateStatus()
    {
        var folders = saver.Load();
        WindowsCountText.Text = folders.Count.ToString();
        TabsCountText.Text = folders.Count.ToString();
        LastSaveText.Text = DateTime.Now.ToString("HH:mm");

        if (folders.Count == 0)
            SessionInfoText.Text = "Нет сохранённых окон.";
        else
            SessionInfoText.Text = string.Join("\n", folders.Take(6));
    }

    private void SaveNow_Click(object sender, RoutedEventArgs e)
    {
        SaveCurrent();
    }

    private void RestoreNow_Click(object sender, RoutedEventArgs e)
    {
        var folders = saver.Load();
        foreach (var f in folders)
        {
            try
            {
                System.Diagnostics.Process.Start("explorer.exe", $"\"{f}\"");
            }
            catch { }
        }
    }

    private void HideToTray_Click(object sender, RoutedEventArgs e)
    {
        this.AppWindow.Hide();
    }

    private void PreviewSavedState_Click(object sender, RoutedEventArgs e)
    {
        var folders = saver.Load();
        SessionInfoText.Text = folders.Count == 0
            ? "Нет сохранённых окон."
            : string.Join("\n", folders);
    }

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        SettingsOverlay.Visibility = Visibility.Visible;
    }

    private void CloseSettings_Click(object sender, RoutedEventArgs e)
    {
        SettingsOverlay.Visibility = Visibility.Collapsed;
    }

    private void ShowGeneralSettings_Click(object sender, RoutedEventArgs e)
    {
        GeneralSettingsPanel.Visibility = Visibility.Visible;
        NotificationsSettingsPanel.Visibility = Visibility.Collapsed;
        HistoryPanel.Visibility = Visibility.Collapsed;
    }

    private void ShowNotificationsSettings_Click(object sender, RoutedEventArgs e)
    {
        GeneralSettingsPanel.Visibility = Visibility.Collapsed;
        NotificationsSettingsPanel.Visibility = Visibility.Visible;
        HistoryPanel.Visibility = Visibility.Collapsed;
    }

    private void ShowHistory_Click(object sender, RoutedEventArgs e)
    {
        GeneralSettingsPanel.Visibility = Visibility.Collapsed;
        NotificationsSettingsPanel.Visibility = Visibility.Collapsed;
        HistoryPanel.Visibility = Visibility.Visible;
    }
}
