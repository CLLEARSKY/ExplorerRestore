using ExplorerRestore.Pages;
using H.NotifyIcon;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System.IO;
using System.Linq;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace ExplorerRestore
{
    public sealed partial class MainWindow : Window
    {
        private bool _isExiting;

        public MainWindow()
        {
            InitializeComponent();

            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);
            AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
            SetupTray();
            AppWindow.Closing += OnAppWindowClosing;
        }

        private void SetupTray()
        {
            var iconPath = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"),
                Path.Combine(AppContext.BaseDirectory, "AppX", "Assets", "AppIcon.ico"),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "AppIcon.ico")
            }.FirstOrDefault(File.Exists)
                ?? throw new FileNotFoundException("The tray icon could not be found.", "AppIcon.ico");

            AppWindow.SetIcon(iconPath);

            using var icon = new System.Drawing.Icon(iconPath);
            TrayIcon.Icon = (System.Drawing.Icon)icon.Clone();

            var menu = new MenuFlyout();
            var showCommand = new XamlUICommand { Label = "Open ExplorerRestore" };
            showCommand.ExecuteRequested += (_, _) => ShowWindow();
            menu.Items.Add(new MenuFlyoutItem
            {
                Command = showCommand,
                Text = showCommand.Label
            });

            menu.Items.Add(new MenuFlyoutSeparator());

            var exitCommand = new XamlUICommand { Label = "Exit" };
            exitCommand.ExecuteRequested += (_, _) => ExitApplication();
            menu.Items.Add(new MenuFlyoutItem
            {
                Command = exitCommand,
                Text = exitCommand.Label
            });

            TrayIcon.ContextFlyout = menu;

            var leftClickCommand = new XamlUICommand();
            leftClickCommand.ExecuteRequested += (_, _) => ShowWindow();
            TrayIcon.LeftClickCommand = leftClickCommand;
        }

        private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            if (_isExiting)
                return;

            args.Cancel = true;
            sender.Hide();
        }

        private void ShowWindow()
        {
            AppWindow.Show();
            if (AppWindow.Presenter is OverlappedPresenter presenter)
                presenter.Restore();
            Activate();
        }

        private void ExitApplication()
        {
            _isExiting = true;
            TrayIcon.Dispose();
            Application.Current.Exit();
        }

        private void TitleBar_PaneToggleRequested(TitleBar sender, object args)
        {
            NavView.IsPaneOpen = !NavView.IsPaneOpen;
        }

        private void TitleBar_BackRequested(TitleBar sender, object args)
        {
            NavFrame.GoBack();
        }

        private void NavView_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
        {
            if (args.IsSettingsSelected)
            {
                NavFrame.Navigate(typeof(SettingsPage));
            }
            else if (args.SelectedItem is NavigationViewItem item)
            {
                switch (item.Tag)
                {
                    case "home":
                        NavFrame.Navigate(typeof(HomePage));
                        break;
                    case "about":
                        NavFrame.Navigate(typeof(AboutPage));
                        break;
                    default:
                        throw new InvalidOperationException($"Unknown navigation item tag: {item.Tag}");
                }
            }
        }
    }
}
