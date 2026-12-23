using ExplorerRestore.Services;
using H.NotifyIcon;
using Microsoft.UI.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Windows.Storage.Pickers;

namespace ExplorerRestore;

public sealed partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly ExplorerMonitorService _monitor;
    private readonly DispatcherTimer _autoSaveTimer;
    private HotkeyManager? _hotkeyManager;
    private bool _isLoadingSettings;

    public MainWindow()
    {
        _settings = AppSettings.Load();
        _monitor = new ExplorerMonitorService(_settings);
        LocalizationService.SetLanguage(_settings.Language);

        _isLoadingSettings = true;
        InitializeComponent();
        LanguageComboBox.ItemsSource = LocalizationService.Languages;
        LanguageComboBox.SelectedValuePath = nameof(LanguageOption.Code);
        ApplyLocalization();
        Closed += OnClosed;

        AppWindow.Resize(new Windows.Graphics.SizeInt32(760, 680));
        LoadAppIcon();

        _autoSaveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMinutes(_settings.AutoSaveIntervalMinutes)
        };
        _autoSaveTimer.Tick += async (_, _) => await AutoSaveAsync();

        LoadSettingsToUI();
        _isLoadingSettings = false;

        SetupTrayMenu();
        SetupHotkeys();

        if (_settings.AutoSaveEnabled)
            _autoSaveTimer.Start();

        _ = LoadLastStateAsync();

        if (_settings.AutoRestoreOnStartup)
            _ = AutoRestoreAsync();

        Log("Window created");
    }

    private void LoadAppIcon()
    {
        try
        {
            var candidates = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"),
                Path.Combine(AppContext.BaseDirectory, "AppIcon.ico"),
                Path.Combine(Directory.GetCurrentDirectory(), "Assets", "AppIcon.ico")
            };

            var iconPath = candidates.FirstOrDefault(File.Exists);
            if (iconPath == null)
            {
                Log("AppIcon.ico not found in any expected location");
                return;
            }

            AppWindow.SetIcon(iconPath);

            using var icon = new System.Drawing.Icon(iconPath);
            TrayIcon.Icon = (System.Drawing.Icon)icon.Clone();

            Log("Icon loaded from: " + iconPath);
        }
        catch (Exception ex)
        {
            Log("Icon load error: " + ex.Message);
        }
    }

    private void LoadSettingsToUI()
    {
        LanguageComboBox.SelectedValue = LocalizationService.CurrentCode;
        AutoSaveToggle.IsOn = _settings.AutoSaveEnabled;
        AutoRestoreToggle.IsOn = _settings.AutoRestoreOnStartup;
        RestoreLayoutToggle.IsOn = _settings.RestoreTabOrderAndWindowPosition;
        StartWithWindowsToggle.IsOn = _settings.StartWithWindows;
        NotificationsToggle.IsOn = _settings.ShowNotifications;
        HotkeysToggle.IsOn = _settings.HotkeysEnabled;
        AutoSaveIntervalNumberBox.Value = _settings.AutoSaveIntervalMinutes;
        HistoryKeepNumberBox.Value = _settings.HistoryKeepCount;
        ExcludedPathsTextBox.Text = string.Join(Environment.NewLine, _settings.ExcludedPaths);
    }

    private void LanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoadingSettings || LanguageComboBox.SelectedItem is not LanguageOption language) return;

        _settings.Language = language.Code;
        LocalizationService.SetLanguage(language.Code);
        _settings.Save();
        ApplyLocalization();
        UpdateStatusUI(_monitor.LastSavedState);
        SetupTrayMenu();
        RefreshHistoryList();
    }

    private void ApplyLocalization()
    {
        SubtitleText.Text = L("subtitle");
        SettingsButton.SetValue(ToolTipService.ToolTipProperty, L("settings"));
        StateLabel.Text = L("state");
        WindowsLabel.Text = L("windows");
        TabsLabel.Text = L("tabs");
        LastLabel.Text = L("last");
        PreviewHintText.Text = L("previewHint");
        LastSessionLabel.Text = L("lastSession");
        PreviewButton.Content = L("preview");
        SaveButton.Content = L("save");
        RestoreButton.Content = L("restore");
        HideButton.Content = L("hide");
        SettingsTitle.Text = L("settings");
        CloseSettingsButton.SetValue(ToolTipService.ToolTipProperty, L("close"));
        GeneralNavigationLabel.Text = L("general");
        NotificationsNavigationLabel.Text = L("notifications");
        HistoryNavigationLabel.Text = L("history");
        GeneralTitle.Text = L("general");
        LanguageComboBox.Header = L("language");
        AutoSaveToggle.Header = L("autoSave");
        AutoRestoreToggle.Header = L("autoRestore");
        RestoreLayoutToggle.Header = L("restoreLayout");
        StartWithWindowsToggle.Header = L("startWindows");
        HotkeysToggle.Header = L("hotkeys");
        HotkeysToggle.OffContent = L("disabled");
        HotkeysToggle.OnContent = L("hotkeyNames");
        AutoSaveIntervalNumberBox.Header = L("saveInterval");
        HistoryKeepNumberBox.Header = L("historyCount");
        ExcludedTitle.Text = L("excluded");
        ExcludedPathsTextBox.Header = L("onePathPerLine");
        SaveSettingsButton.Content = L("saveSettings");
        NotificationsTitle.Text = L("notifications");
        NotificationsToggle.Header = L("trayNotifications");
        NotificationsDescription.Text = L("notificationsDescription");
        HistoryTitle.Text = L("historyTitle");
        HistoryDescription.Text = L("historyDescription");
        HistorySearchBox.PlaceholderText = L("historySearchPlaceholder");
        ExportSessionButton.Content = L("exportSession");
        ImportSessionButton.Content = L("importSession");
        this.Title = "Explorer Restore";
    }

    private static string L(string key) => LocalizationService.Get(key);

    private void SettingChanged(object sender, RoutedEventArgs e)
    {
        if (_isLoadingSettings) return;

        _settings.AutoSaveEnabled = AutoSaveToggle.IsOn;
        _settings.AutoRestoreOnStartup = AutoRestoreToggle.IsOn;
        _settings.RestoreTabOrderAndWindowPosition = RestoreLayoutToggle.IsOn;
        _settings.StartWithWindows = StartWithWindowsToggle.IsOn;
        _settings.ShowNotifications = NotificationsToggle.IsOn;
        _settings.HotkeysEnabled = HotkeysToggle.IsOn;
        _settings.Save();

        if (_settings.AutoSaveEnabled)
            _autoSaveTimer.Start();
        else
            _autoSaveTimer.Stop();

        UpdateStartWithWindows();
        SetupHotkeys();
    }

    private void AutoSaveIntervalChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_isLoadingSettings || double.IsNaN(sender.Value)) return;
        _settings.AutoSaveIntervalMinutes = Math.Max(1, (int)sender.Value);
        _autoSaveTimer.Interval = TimeSpan.FromMinutes(_settings.AutoSaveIntervalMinutes);
        _settings.Save();
    }

    private void HistoryKeepChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_isLoadingSettings || double.IsNaN(sender.Value)) return;
        _settings.HistoryKeepCount = Math.Max(1, (int)sender.Value);
        _settings.Save();
    }

    private void ExcludedPathsChanged(object sender, TextChangedEventArgs e)
    {
        if (_isLoadingSettings) return;

        _settings.ExcludedPaths = ExcludedPathsTextBox.Text
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(path => path.Trim().TrimEnd('\\'))
            .Where(path => path.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        ExcludedPathsChanged(ExcludedPathsTextBox, null!);
        _settings.Save();
        ShowNotification(L("settingsSaved"));
    }
    private void SetupHotkeys()
    {
        _hotkeyManager?.Dispose();
        _hotkeyManager = null;
        if (!_settings.HotkeysEnabled) return;

        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
        if (hwnd == IntPtr.Zero) return;

        _hotkeyManager = new HotkeyManager(hwnd);
        _hotkeyManager.SaveRequested += async () =>
        {
            await _monitor.SaveCurrentStateAsync();
            UpdateStatusUI(_monitor.LastSavedState);
            ShowNotification(LocalizationService.Format("saved", _monitor.LastSavedState?.Windows.Count ?? 0));
        };
        _hotkeyManager.RestoreRequested += async () =>
        {
            await _monitor.RestoreWindowsAsync();
            ShowNotification(L("restoreComplete"));
        };
        _hotkeyManager.Register();
    }

    private void UpdateStartWithWindows()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\\Microsoft\\Windows\\CurrentVersion\\Run", true);
            if (key == null) return;

            const string name = "ExplorerRestore";
            if (_settings.StartWithWindows)
            {
                var exe = Environment.ProcessPath ?? "";
                if (!string.IsNullOrEmpty(exe))
                    key.SetValue(name, $"\"{exe}\"");
            }
            else
            {
                key.DeleteValue(name, false);
            }
        }
        catch (Exception ex)
        {
            Log("StartWithWindows error: " + ex.Message);
        }
    }

    private async Task AutoRestoreAsync()
    {
        await Task.Delay(1500);
        var state = await _monitor.LoadLastStateAsync();
        if (state != null && state.Windows.Count > 0)
        {
            await _monitor.RestoreWindowsAsync(state);
            ShowNotification(LocalizationService.Format("autoRestored", state.Windows.Count));
            Log("Auto-restored on startup");
        }
    }

    private void SetupTrayMenu()
    {
        var menu = new MenuFlyout();

        var showCmd = new XamlUICommand { Label = L("showWindow") };
        showCmd.ExecuteRequested += (_, _) => ShowMainWindow();
        menu.Items.Add(new MenuFlyoutItem { Command = showCmd, Text = L("showWindow") });

        menu.Items.Add(new MenuFlyoutSeparator());

        var saveCmd = new XamlUICommand { Label = L("saveNow") };
        saveCmd.ExecuteRequested += async (_, _) =>
        {
            await _monitor.SaveCurrentStateAsync();
            UpdateStatusUI(_monitor.LastSavedState);
            ShowNotification(LocalizationService.Format("saved", _monitor.LastSavedState?.Windows.Count ?? 0));
        };
        menu.Items.Add(new MenuFlyoutItem { Command = saveCmd, Text = L("saveNow") });

        var restoreCmd = new XamlUICommand { Label = L("restore") };
        restoreCmd.ExecuteRequested += async (_, _) =>
        {
            await _monitor.RestoreWindowsAsync();
            ShowNotification(L("restoreComplete"));
        };
        menu.Items.Add(new MenuFlyoutItem { Command = restoreCmd, Text = L("restore") });

        menu.Items.Add(new MenuFlyoutSeparator());

        var exitCmd = new XamlUICommand { Label = L("exit") };
        exitCmd.ExecuteRequested += (_, _) => ExitApp();
        menu.Items.Add(new MenuFlyoutItem { Command = exitCmd, Text = L("exit") });

        TrayIcon.ContextFlyout = menu;

        var leftClickCmd = new XamlUICommand();
        leftClickCmd.ExecuteRequested += (_, _) => ShowMainWindow();
        TrayIcon.LeftClickCommand = leftClickCmd;
    }

    private void ShowNotification(string message)
    {
        if (!_settings.ShowNotifications) return;
        try
        {
            TrayIcon.ShowNotification("Explorer Restore", message);
        }
        catch { }
    }

    private async Task LoadLastStateAsync()
    {
        var state = await _monitor.LoadLastStateAsync();
        UpdateStatusUI(state);
    }

    private async Task AutoSaveAsync()
    {
        if (!_settings.AutoSaveEnabled) return;
        await _monitor.SaveCurrentStateAsync();
        UpdateStatusUI(_monitor.LastSavedState);
        ShowNotification(LocalizationService.Format("autoSaved", _monitor.LastSavedState?.Windows.Count ?? 0));
        Log("Auto-saved");
    }

    private void UpdateStatusUI(SavedState? state)
    {
        if (StatusText == null) return;

        if (state == null || state.Windows.Count == 0)
        {
            StatusText.Text = L("active");
            WindowsCountText.Text = "0";
            TabsCountText.Text = "0";
            LastSaveText.Text = "—";
            SessionInfoText.Text = L("noWindows");
            return;
        }

        var groups = ExplorerMonitorService.GetStateWindowGroups(state);
        StatusText.Text = L("savedStatus");
        WindowsCountText.Text = groups.Count.ToString();
        TabsCountText.Text = state.Windows.Count.ToString();
        LastSaveText.Text = state.SavedAt.ToString("HH:mm");

        var lines = groups.Take(6).Select((group, index) =>
        {
            var tabs = group.OrderBy(window => window.TabIndex).Select(window => Path.GetFileName(window.Path)).Take(3);
            return LocalizationService.Format("windowLine", index + 1, string.Join(", ", tabs));
        });
        SessionInfoText.Text = string.Join(Environment.NewLine, lines);
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        args.Handled = true;
        HideWindow();
    }

    private void HideToTray_Click(object sender, RoutedEventArgs e) => HideWindow();

    private void OpenSettings_Click(object sender, RoutedEventArgs e)
    {
        GeneralSettingsPanel.Visibility = Visibility.Visible;
        NotificationsSettingsPanel.Visibility = Visibility.Collapsed;
        HistoryPanel.Visibility = Visibility.Collapsed;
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
        RefreshHistoryList();
    }

    private void HistorySearch_Changed(object sender, TextChangedEventArgs e) => RefreshHistoryList();

    private void RefreshHistoryList()
    {
        HistoryList.Children.Clear();
        var allHistory = _monitor.GetHistory();
        var searchTerm = HistorySearchBox.Text.Trim();
        var culture = System.Globalization.CultureInfo.GetCultureInfo(LocalizationService.CurrentCode);
        var history = string.IsNullOrEmpty(searchTerm)
            ? allHistory
            : allHistory.Where(state =>
                (!string.IsNullOrWhiteSpace(state.Label) && state.Label.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)) ||
                state.SavedAt.ToString("g", culture).Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                state.SavedAt.ToString("dd.MM.yyyy HH:mm:ss", culture).Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                state.Windows.Any(window => window.Path?.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) == true))
                .ToList();

        HistoryCountText.Text = LocalizationService.Format("historySearchCount", history.Count, allHistory.Count);
        if (allHistory.Count == 0 || history.Count == 0)
        {
            HistoryList.Children.Add(new TextBlock
            {
                Text = allHistory.Count == 0 ? L("noHistory") : L("historyNoMatches"),
                Opacity = 0.65,
                TextWrapping = TextWrapping.Wrap
            });
            return;
        }

        foreach (var state in history)
        {
            var card = new Border
            {
                CornerRadius = new Microsoft.UI.Xaml.CornerRadius(8),
                Padding = new Microsoft.UI.Xaml.Thickness(12),
                Background = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["CardBackgroundFillColorDefaultBrush"]
            };
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var info = new StackPanel();
            var timestamp = state.SavedAt.ToString("dd.MM.yyyy HH:mm:ss");
            if (!string.IsNullOrWhiteSpace(state.Label))
            {
                info.Children.Add(new TextBlock
                {
                    Text = state.Label,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    TextWrapping = TextWrapping.Wrap
                });
                info.Children.Add(new TextBlock
                {
                    Text = state.IsPinned ? timestamp + " · " + L("pinned") : timestamp,
                    Opacity = 0.65,
                    FontSize = 12
                });
            }
            else
            {
                info.Children.Add(new TextBlock
                {
                    Text = state.IsPinned ? timestamp + " · " + L("pinned") : timestamp,
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
                });
            }
            info.Children.Add(new TextBlock
            {
                Text = LocalizationService.Format("windowTabs", ExplorerMonitorService.GetStateWindowGroups(state).Count, state.Windows.Count),
                Opacity = 0.65,
                FontSize = 12
            });

            foreach (var path in state.Windows.Select(w => w.Path).Distinct(StringComparer.OrdinalIgnoreCase).Take(5))
            {
                info.Children.Add(new TextBlock
                {
                    Text = "• " + path,
                    FontSize = 11,
                    Opacity = 0.72,
                    TextWrapping = TextWrapping.Wrap
                });
            }

            if (state.Windows.Select(w => w.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 5)
            {
                info.Children.Add(new TextBlock
                {
                    Text = L("moreFolders"),
                    FontSize = 11,
                    Opacity = 0.72
                });
            }

            grid.Children.Add(info);

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                VerticalAlignment = VerticalAlignment.Center
            };
            var pin = new Button { Content = state.IsPinned ? L("unpin") : L("pin"), Tag = state };
            pin.Click += PinHistory_Click;
            var restore = new Button { Content = L("restoreThis"), Tag = state };
            restore.Click += RestoreHistory_Click;
            var rename = new Button { Content = L("rename"), Tag = state };
            rename.Click += RenameHistory_Click;
            var delete = new Button { Content = L("delete"), Tag = state };
            delete.Click += DeleteHistory_Click;
            actions.Children.Add(pin);
            actions.Children.Add(restore);
            actions.Children.Add(rename);
            actions.Children.Add(delete);
            Grid.SetColumn(actions, 1);
            grid.Children.Add(actions);
            card.Child = grid;
            HistoryList.Children.Add(card);
        }
    }

    private async void PreviewSavedState_Click(object sender, RoutedEventArgs e)
    {
        var state = await _monitor.LoadLastStateAsync();
        var content = new StackPanel { Spacing = 8 };
        if (state == null || state.Windows.Count == 0)
        {
            content.Children.Add(new TextBlock { Text = L("noSavedFolders") });
        }
        else
        {
            content.Children.Add(new TextBlock
            {
                Text = LocalizationService.Format("savedAt", state.SavedAt.ToString("g", System.Globalization.CultureInfo.GetCultureInfo(LocalizationService.CurrentCode))),
                FontWeight = FontWeights.SemiBold
            });
            var openPaths = _monitor.GetOpenExplorerWindows()
                .Select(window => Path.TrimEndingDirectorySeparator(Path.GetFullPath(window.Path)))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var groups = ExplorerMonitorService.GetStateWindowGroups(state);
            for (var groupIndex = 0; groupIndex < groups.Count; groupIndex++)
            {
                var group = groups[groupIndex];
                content.Children.Add(new TextBlock
                {
                    Text = LocalizationService.Format("windowTabs", groupIndex + 1, group.Count),
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 8, 0, 0)
                });
                foreach (var item in group.OrderBy(window => window.TabIndex))
                {
                    var path = item.Path;
                    var exists = Directory.Exists(path) || File.Exists(path);
                    var folderPath = File.Exists(path) && !Directory.Exists(path)
                        ? Path.GetDirectoryName(Path.GetFullPath(path)) ?? path
                        : path;
                    var normalizedFolderPath = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folderPath));
                    var isOpen = exists && openPaths.Contains(normalizedFolderPath);
                    var status = !exists ? L("willCreate") : isOpen ? L("alreadyOpen") : L("willRestore");
                    content.Children.Add(new TextBlock
                    {
                        Text = $"{status}: {path}",
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(8, 0, 0, 0)
                    });
                }
            }
        }

        var dialog = new ContentDialog
        {
            Title = L("previewTitle"),
            Content = new ScrollViewer { Content = content, MaxHeight = 420 },
            CloseButtonText = L("close"),
            XamlRoot = Content.XamlRoot
        };
        await dialog.ShowAsync();
    }

    private async void RestoreHistory_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SavedState state }) return;
        var confirmation = new ContentDialog
        {
            Title = L("restoreConfirmTitle"),
            Content = L("restoreConfirmBody"),
            PrimaryButtonText = L("restore"),
            CloseButtonText = L("cancel"),
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = Content.XamlRoot
        };
        if (await confirmation.ShowAsync() != ContentDialogResult.Primary) return;

        try
        {
            await _monitor.RestoreHistoryAsync(state);
            ShowNotification(L("historySaved"));
        }
        catch (Exception ex)
        {
            Log("History restore error: " + ex.Message);
            var errorDialog = new ContentDialog
            {
                Title = L("historyRestoreError"),
                Content = ex.Message,
                CloseButtonText = L("close"),
                XamlRoot = Content.XamlRoot
            };
            await errorDialog.ShowAsync();
        }
    }

    private void PinHistory_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SavedState state }) return;
        _monitor.SetHistoryPinned(state, !state.IsPinned);
        RefreshHistoryList();
    }

    private async void RenameHistory_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SavedState state }) return;

        var textBox = new TextBox
        {
            Text = state.Label ?? "",
            PlaceholderText = L("renamePlaceholder"),
            MaxLength = ExplorerMonitorService.MaxHistoryLabelLength
        };
        var dialog = new ContentDialog
        {
            Title = L("renameTitle"),
            Content = textBox,
            PrimaryButtonText = L("save"),
            CloseButtonText = L("cancel"),
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = Content.XamlRoot
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        _monitor.RenameHistory(state, textBox.Text);
        RefreshHistoryList();
    }

    private async void DeleteHistory_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: SavedState state }) return;

        var confirmation = new ContentDialog
        {
            Title = L("deleteHistoryTitle"),
            Content = L("deleteHistoryBody"),
            PrimaryButtonText = L("delete"),
            CloseButtonText = L("cancel"),
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = Content.XamlRoot
        };
        if (await confirmation.ShowAsync() != ContentDialogResult.Primary) return;

        _monitor.DeleteHistory(state);
        RefreshHistoryList();
    }

    private async void ExportSession_Click(object sender, RoutedEventArgs e)
    {
        var state = _monitor.LastSavedState ?? await _monitor.LoadLastStateAsync();
        if (!SessionTransfer.HasExportableWindows(state))
        {
            ShowNotification(L("noSessionToExport"));
            return;
        }

        try
        {
            var picker = new FileSavePicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
            picker.FileTypeChoices.Add(L("jsonFileType"), new List<string> { ".json" });
            picker.SuggestedFileName = $"explorer-session-{DateTime.Now:yyyyMMdd_HHmmss}";
            picker.DefaultFileExtension = ".json";

            var file = await picker.PickSaveFileAsync();
            if (file == null) return;

            await _monitor.ExportSavedStateAsync(file.Path);
            ShowNotification(L("sessionExported"));
        }
        catch (Exception ex)
        {
            Log("Session export error: " + ex.Message);
            var errorDialog = new ContentDialog
            {
                Title = L("exportSessionError"),
                Content = ex.Message,
                CloseButtonText = L("close"),
                XamlRoot = Content.XamlRoot
            };
            await errorDialog.ShowAsync();
        }
    }

    private async void ImportSession_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var picker = new FileOpenPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
            picker.FileTypeFilter.Add(".json");

            var file = await picker.PickSingleFileAsync();
            if (file == null) return;

            await _monitor.ImportSessionAsync(file.Path);
            UpdateStatusUI(_monitor.LastSavedState);
            RefreshHistoryList();
            ShowNotification(L("sessionImported"));
        }
        catch (Exception ex)
        {
            Log("Session import error: " + ex.Message);
            var errorDialog = new ContentDialog
            {
                Title = L("importSessionError"),
                Content = ex.Message,
                CloseButtonText = L("close"),
                XamlRoot = Content.XamlRoot
            };
            await errorDialog.ShowAsync();
        }
    }

    private void ShowMainWindow()
    {
        try
        {
            AppWindow.Show();
            Activate();
            if (AppWindow.Presenter is OverlappedPresenter presenter)
                presenter.Restore();

            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            if (hwnd != IntPtr.Zero)
            {
                PInvoke.ShowWindow(hwnd, 9);
                PInvoke.SetForegroundWindow(hwnd);
            }
        }
        catch (Exception ex) { Log("Show error: " + ex.Message); }
    }

    private void HideWindow()
    {
        try { AppWindow.Hide(); }
        catch { }
    }

    private async void SaveNow_Click(object sender, RoutedEventArgs e)
    {
        await _monitor.SaveCurrentStateAsync();
        UpdateStatusUI(_monitor.LastSavedState);
        ShowNotification(LocalizationService.Format("saved", _monitor.LastSavedState?.Windows.Count ?? 0));
    }

    private async void RestoreNow_Click(object sender, RoutedEventArgs e)
    {
        await _monitor.RestoreWindowsAsync();
        ShowNotification(L("restoreComplete"));
    }

    private void ExitApp()
    {
        _autoSaveTimer.Stop();
        _hotkeyManager?.Dispose();
        TrayIcon?.Dispose();
        Application.Current.Exit();
    }

    private static void Log(string message)
    {
        Debug.WriteLine($"[ExplorerRestore] {DateTime.Now:HH:mm:ss} {message}");
    }
}

internal static class PInvoke
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
