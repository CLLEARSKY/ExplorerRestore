using ExplorerRestore.Services;
using H.NotifyIcon;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ExplorerRestore;

public sealed partial class MainWindow : Window
{
    TaskbarIcon? tray;
    ExplorerMonitor monitor = new();
    StateSaver saver = new();

    public MainWindow()
    {
        this.InitializeComponent();
        this.AppWindow.Hide();

        SetupTray();
        SaveCurrent();
        LoadList();

        RefreshButton.Click += (s, e) => { SaveCurrent(); LoadList(); };
        RestoreButton.Click += (s, e) => Restore();
    }

    void SetupTray()
    {
        tray = new TaskbarIcon();
        tray.ToolTipText = "ExplorerRestore";

        var menu = new MenuFlyout();

        var showItem = new MenuFlyoutItem { Text = "Show window" };
        showItem.Click += (s, e) => { this.AppWindow.Show(); LoadList(); };

        var saveItem = new MenuFlyoutItem { Text = "Save now" };
        saveItem.Click += (s, e) => { SaveCurrent(); LoadList(); };

        var restoreItem = new MenuFlyoutItem { Text = "Restore" };
        restoreItem.Click += (s, e) => Restore();

        var exitItem = new MenuFlyoutItem { Text = "Exit" };
        exitItem.Click += (s, e) => Application.Current.Exit();

        menu.Items.Add(showItem);
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(saveItem);
        menu.Items.Add(restoreItem);
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(exitItem);

        tray.ContextFlyout = menu;
        tray.ForceCreate();
    }

    void SaveCurrent()
    {
        var folders = monitor.GetOpenFolders();
        saver.Save(folders);
    }

    void LoadList()
    {
        var folders = saver.Load();
        FoldersList.ItemsSource = folders;
    }

    void Restore()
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
}
