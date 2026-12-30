using H.NotifyIcon;
using Microsoft.UI.Xaml;

namespace ExplorerRestore;

public sealed partial class MainWindow : Window
{
    private TaskbarIcon? tray;

    public MainWindow()
    {
        this.InitializeComponent();

        // start hidden, we use tray
        this.AppWindow.Hide();

        SetupTray();
    }

    void SetupTray()
    {
        tray = new TaskbarIcon();
        tray.ToolTipText = "ExplorerRestore";
        tray.ForceCreate();
    }
}
