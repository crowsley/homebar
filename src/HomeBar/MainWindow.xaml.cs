using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using Application = System.Windows.Application;
using Brush = System.Windows.Media.Brush;
using Button = System.Windows.Controls.Button;
using Clipboard = System.Windows.Clipboard;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Cursors = System.Windows.Input.Cursors;
using DataFormats = System.Windows.DataFormats;
using DataObject = System.Windows.DataObject;
using DragDrop = System.Windows.DragDrop;
using DragDropEffects = System.Windows.DragDropEffects;
using DragEventArgs = System.Windows.DragEventArgs;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Image = System.Windows.Controls.Image;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MessageBox = System.Windows.MessageBox;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using Orientation = System.Windows.Controls.Orientation;
using Point = System.Windows.Point;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;
using SystemColors = System.Windows.SystemColors;
using HomeBar.Interop;
using HomeBar.Models;
using HomeBar.Services;

namespace HomeBar;

public partial class MainWindow : Window
{
    private readonly SettingsStore _store;
    private BarSettings _settings;
    private AppBar? _appBar;
    private readonly DispatcherTimer _hideTimer = new();
    private readonly DispatcherTimer _protectionTimer = new() { Interval = TimeSpan.FromSeconds(5) };
    private DateTime _lastActivity = DateTime.Now;
    private Point _dragStart;
    private Point _itemDragStart;
    private bool _dragArmed;
    private bool _dragging;
    private bool _popupOpen;
    private PinnedItem? _draggedItem;
    private readonly Border _insertionMarker = new()
    {
        Background = new SolidColorBrush(Color.FromRgb(126, 91, 239)),
        CornerRadius = new CornerRadius(2)
    };
    private HwndSource? _source;
    private bool _hotkeyRegistered;
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x4842;

    private App AppHost => (App)Application.Current;

    public MainWindow(SettingsStore store, BarSettings settings)
    {
        InitializeComponent();
        _store = store;
        _settings = settings;
        Title = $"Home Bar — {_settings.Name}";
        _hideTimer.Tick += (_, _) => CollapseBar();
        _protectionTimer.Tick += (_, _) => CheckScreenProtection();
        _protectionTimer.Start();
        PreviewMouseMove += (_, _) => RecordActivity();
        PreviewMouseDown += (_, _) => RecordActivity();
        MouseEnter += (_, _) => { RecordActivity(); RevealBar(); };
        MouseLeave += (_, _) => StartHideTimer();
        ApplySettings();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _appBar = new AppBar(this);
        _source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        _source?.AddHook(WindowMessageHook);
        ApplySettings();
        _ = CheckForUpdatesAsync(false);
    }

    protected override void OnClosed(EventArgs e)
    {
        _appBar?.Dispose();
        if (_hotkeyRegistered)
            UnregisterHotKey(new WindowInteropHelper(this).Handle, HotkeyId);
        _source?.RemoveHook(WindowMessageHook);
        base.OnClosed(e);
    }

    private void RenderItems()
    {
        ItemsPanel.Children.Clear();
        DropHint.Visibility = _settings.Items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        var items = _settings.ReverseOrder ? _settings.Items.AsEnumerable().Reverse() : _settings.Items;
        var vertical = _settings.Edge is "Left" or "Right";
        foreach (var item in items)
        {
            if (item.IsSeparator)
            {
                var sepWidth = vertical ? Math.Max(8, Math.Min(_settings.Height - 8, _settings.IconSize)) : Math.Max(1, _settings.SeparatorWidth);
                var sepHeight = vertical ? Math.Max(1, _settings.SeparatorWidth) : Math.Max(8, Math.Min(_settings.Height - 8, _settings.IconSize));
                var sepMargin = vertical
                    ? new Thickness(_settings.VerticalMargin, _settings.HorizontalMargin, _settings.VerticalMargin, _settings.HorizontalMargin)
                    : new Thickness(_settings.HorizontalMargin, _settings.VerticalMargin, _settings.HorizontalMargin, _settings.VerticalMargin);

                Brush sepBg = _settings.SeparatorStyle switch
                {
                    "Blank" => System.Windows.Media.Brushes.Transparent,
                    "Dots" => new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
                    _ => new SolidColorBrush(Color.FromArgb(50, 255, 255, 255))
                };

                var separator = new Border
                {
                    Width = sepWidth,
                    Height = sepHeight,
                    Margin = sepMargin,
                    Background = sepBg,
                    Tag = item,
                    Cursor = _settings.Locked ? Cursors.Arrow : Cursors.Hand
                };

                if (_settings.SeparatorStyle == "Dots")
                {
                    separator.CornerRadius = new CornerRadius(Math.Min(sepWidth, sepHeight) / 2.0);
                }
                else if (_settings.SeparatorStyle == "Line" && (sepWidth == 1 || sepHeight == 1))
                {
                    separator.CornerRadius = new CornerRadius(0);
                }

                separator.PreviewMouseLeftButtonDown += Item_PreviewMouseLeftButtonDown;
                separator.PreviewMouseMove += Item_PreviewMouseMove;
                ItemsPanel.Children.Add(separator);
                continue;
            }
            var image = new Image { Width = 32, Height = 32, Stretch = Stretch.Uniform };
            image.Width = image.Height = _settings.IconSize;
            image.Source = IconService.ForPath(item.Path);
            if (image.Source is BitmapSource bitmap) bitmap.Freeze();

            object content = image;
            if (_settings.ShowLabels)
            {
                content = new StackPanel
                {
                    Children =
                    {
                        image,
                        new TextBlock
                        {
                            Text = item.Name, Foreground = (Brush)FindResource("TextBrush"),
                            FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis,
                            MaxWidth = Math.Max(56, _settings.IconSize + 24), HorizontalAlignment = HorizontalAlignment.Center
                        }
                    }
                };
            }

            var btnWidth = Math.Max(_settings.TouchMode ? 64 : 32, _settings.IconSize + (_settings.HorizontalMargin * 2));
            var maxBtnHeight = Math.Max(20, _settings.Height - 4);
            var targetBtnHeight = _settings.IconSize + (_settings.ShowLabels ? 30 : (_settings.VerticalMargin * 2));
            var btnHeight = Math.Max(_settings.TouchMode ? 64 : 24, Math.Min(maxBtnHeight, targetBtnHeight));

            var button = new Button
            {
                Style = (Style)FindResource("BarButton"),
                Width = btnWidth,
                Height = btnHeight,
                Margin = new Thickness(_settings.HorizontalMargin, _settings.VerticalMargin, _settings.HorizontalMargin, _settings.VerticalMargin),
                Content = content,
                ToolTip = _settings.ShowTooltips ? $"{item.Name}\n{item.Path}" : null,
                Tag = item
            };
            button.Click += Item_Click;
            AutomationProperties.SetName(button, $"Open {item.Name}");
            AutomationProperties.SetHelpText(button, item.Path);
            button.PreviewMouseLeftButtonDown += Item_PreviewMouseLeftButtonDown;
            button.PreviewMouseMove += Item_PreviewMouseMove;

            var menu = new ContextMenu();
            ApplyMenuColors(menu);
            TrackPopup(menu);
            var open = new MenuItem { Header = "Open", Tag = item };
            open.Click += Item_Click;
            var remove = new MenuItem { Header = "Remove from Home Bar", Tag = item };
            remove.Click += Remove_Click;
            menu.Items.Add(open);
            if (!_settings.Locked)
            {
                menu.Items.Add(new Separator());
                menu.Items.Add(remove);
            }
            button.ContextMenu = menu;
            ItemsPanel.Children.Add(button);
        }
    }

    private static void Item_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not PinnedItem item) return;
        if (Directory.Exists(item.Path) && sender is Button button)
        {
            ((MainWindow)Window.GetWindow(button)).ShowFolderFlyout(button, item.Path);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(item.Path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Home Bar couldn't open this item.\n\n{ex.Message}", "Home Bar",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not PinnedItem item) return;
        _settings.Items.Remove(item);
        SaveAndRefresh();
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        var internalItem = e.Data.GetDataPresent("HomeBar.PinnedItem");
        var files = e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = !_settings.Locked && (internalItem || files)
            ? internalItem ? DragDropEffects.Move : DragDropEffects.Link
            : DragDropEffects.None;
        if (e.Effects != DragDropEffects.None) ShowInsertionMarker(e.GetPosition(ItemsPanel));
        e.Handled = true;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (_settings.Locked) return;
        var markerIndex = ItemsPanel.Children.IndexOf(_insertionMarker);
        RemoveInsertionMarker();
        if (e.Data.GetData("HomeBar.PinnedItem") is PinnedItem moved)
        {
            var source = AppHost.Settings.Bars.FirstOrDefault(bar => bar.Items.Any(x => x.Id == moved.Id));
            source?.Items.RemoveAll(x => x.Id == moved.Id);
            var index = _settings.ReverseOrder ? _settings.Items.Count - markerIndex : markerIndex;
            _settings.Items.Insert(Math.Clamp(index, 0, _settings.Items.Count), moved);
            AppHost.Save();
            foreach (MainWindow window in Application.Current.Windows.OfType<MainWindow>())
                window.RenderItems();
            return;
        }
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths) return;
        foreach (var path in paths.Where(File.Exists).Concat(paths.Where(Directory.Exists)))
        {
            var storedPath = ShortcutLibrary.ImportIfShortcut(path);
            if (_settings.Items.Any(x => string.Equals(x.Path, storedPath, StringComparison.OrdinalIgnoreCase))) continue;
            _settings.Items.Add(new PinnedItem
            {
                Name = Directory.Exists(path) ? new DirectoryInfo(path).Name : Path.GetFileNameWithoutExtension(path),
                Path = storedPath
            });
        }
        SaveAndRefresh();
    }

    private void Window_DragLeave(object sender, DragEventArgs e) => RemoveInsertionMarker();

    private void Item_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _itemDragStart = e.GetPosition(this);
        _draggedItem = (sender as FrameworkElement)?.Tag as PinnedItem;
    }

    private void Item_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_settings.Locked || _draggedItem is null || e.LeftButton != MouseButtonState.Pressed) return;
        var point = e.GetPosition(this);
        if (Math.Abs(point.X - _itemDragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(point.Y - _itemDragStart.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        var data = new DataObject("HomeBar.PinnedItem", _draggedItem);
        DragDrop.DoDragDrop((DependencyObject)sender, data, DragDropEffects.Move);
        _draggedItem = null;
        RemoveInsertionMarker();
    }

    private void ShowInsertionMarker(Point pointer)
    {
        RemoveInsertionMarker();
        var vertical = _settings.Edge is "Left" or "Right";
        var index = 0;
        foreach (UIElement child in ItemsPanel.Children)
        {
            if (child is not FrameworkElement element) continue;
            var position = element.TranslatePoint(new Point(), ItemsPanel);
            var midpoint = vertical ? position.Y + element.ActualHeight / 2 : position.X + element.ActualWidth / 2;
            var coordinate = vertical ? pointer.Y : pointer.X;
            if (coordinate < midpoint) break;
            index++;
        }
        _insertionMarker.Width = vertical ? Math.Max(24, _settings.IconSize) : 3;
        _insertionMarker.Height = vertical ? 3 : Math.Max(24, _settings.IconSize);
        _insertionMarker.Margin = vertical ? new Thickness(0, 3, 0, 3) : new Thickness(3, 0, 3, 0);
        ItemsPanel.Children.Insert(Math.Clamp(index, 0, ItemsPanel.Children.Count), _insertionMarker);
    }

    private void RemoveInsertionMarker()
    {
        if (ItemsPanel.Children.Contains(_insertionMarker))
            ItemsPanel.Children.Remove(_insertionMarker);
    }

    private void Menu_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu();
        ApplyMenuColors(menu);
        TrackPopup(menu);
        var add = new MenuItem { Header = "New" };
        var addShortcut = new MenuItem { Header = "Shortcut or file…" };
        addShortcut.Click += (_, _) => AddFile();
        var addFolder = new MenuItem { Header = "Folder…" };
        addFolder.Click += (_, _) => AddFolder();
        var addSeparator = new MenuItem { Header = "Separator" };
        addSeparator.Click += (_, _) =>
        {
            _settings.Items.Add(new PinnedItem { Name = "Separator", IsSeparator = true });
            SaveAndRefresh();
        };
        add.Items.Add(addShortcut);
        add.Items.Add(addFolder);
        add.Items.Add(new Separator());
        add.Items.Add(addSeparator);
        add.IsEnabled = !_settings.Locked;

        var clear = new MenuItem { Header = "Clear Home Bar…", IsEnabled = !_settings.Locked };
        clear.Click += (_, _) =>
        {
            if (MessageBox.Show("Remove every item from Home Bar?", "Home Bar",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            _settings.Items.Clear();
            SaveAndRefresh();
        };
        var locked = new MenuItem { Header = "Lock Home Bar", IsCheckable = true, IsChecked = _settings.Locked };
        locked.Click += (_, _) => { _settings.Locked = !_settings.Locked; SaveAndRefresh(); };
        var position = new MenuItem { Header = "Position" };
        foreach (var edge in new[] { "Top", "Bottom", "Left", "Right" })
        {
            var positionItem = new MenuItem
            {
                Header = edge,
                IsCheckable = true,
                IsChecked = _settings.Edge == edge,
                Tag = edge
            };
            positionItem.Click += (item, _) => SetEdge((string)((MenuItem)item).Tag);
            position.Items.Add(positionItem);
        }
        var sort = new MenuItem { Header = "Sort alphabetically", IsEnabled = !_settings.Locked };
        sort.Click += (_, _) =>
        {
            var separators = _settings.Items.Where(x => x.IsSeparator).ToList();
            _settings.Items = _settings.Items.Where(x => !x.IsSeparator)
                .OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).Concat(separators).ToList();
            SaveAndRefresh();
        };
        var settings = new MenuItem { Header = "Settings" };
        settings.Click += (_, _) => new SettingsWindow(_settings, ApplySettings) { Owner = this }.ShowDialog();
        var bars = new MenuItem { Header = "Bars" };
        var newBar = new MenuItem { Header = "Create another bar" };
        newBar.Click += (_, _) => AppHost.CreateBar();
        var deleteBar = new MenuItem
        {
            Header = "Delete this bar…",
            IsEnabled = AppHost.Settings.Bars.Count > 1
        };
        deleteBar.Click += (_, _) =>
        {
            if (MessageBox.Show($"Delete the “{_settings.Name}” bar?", "Home Bar",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                AppHost.DeleteBar(this, _settings);
        };
        bars.Items.Add(newBar);
        bars.Items.Add(deleteBar);
        bars.Items.Add(new Separator());
        foreach (var bar in AppHost.Settings.Bars)
        {
            var switchBar = new MenuItem
            {
                Header = bar.Name,
                IsCheckable = true,
                IsChecked = ReferenceEquals(bar, _settings),
                IsEnabled = false
            };
            bars.Items.Add(switchBar);
        }
        var ai = new MenuItem { Header = "AI tools", IsEnabled = _settings.AiLauncherEnabled };
        var askAi = new MenuItem { Header = "Ask AI…" };
        askAi.Click += (_, _) => ShowAiLauncher();
        var askClipboard = new MenuItem { Header = "Ask AI about clipboard text…" };
        askClipboard.Click += (_, _) =>
        {
            string prompt = "";
            try { if (Clipboard.ContainsText()) prompt = Clipboard.GetText(); } catch { }
            ShowAiLauncher(prompt);
        };
        ai.Items.Add(askAi);
        ai.Items.Add(askClipboard);
        var shortcuts = new MenuItem { Header = "Create Windows shortcuts" };
        var desktopShortcut = new MenuItem { Header = "Create Desktop shortcut" };
        desktopShortcut.Click += (_, _) => CreateShortcut(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), true);
        var startShortcut = new MenuItem { Header = "Add to Start menu" };
        startShortcut.Click += (_, _) => CreateShortcut(
            Environment.GetFolderPath(Environment.SpecialFolder.Programs), false);
        shortcuts.Items.Add(desktopShortcut);
        shortcuts.Items.Add(startShortcut);
        var backup = new MenuItem { Header = "Backup and recovery" };
        var export = new MenuItem { Header = "Export settings…" };
        export.Click += (_, _) => ExportSettings();
        var import = new MenuItem { Header = "Import settings…" };
        import.Click += (_, _) => ImportSettings();
        var dataFolder = new MenuItem { Header = "Open settings folder" };
        dataFolder.Click += (_, _) => Process.Start(new ProcessStartInfo(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HomeBar"))
            { UseShellExecute = true });
        var shortcutLibrary = new MenuItem { Header = "Open shortcut library" };
        shortcutLibrary.Click += (_, _) =>
        {
            Directory.CreateDirectory(ShortcutLibrary.Folder);
            Process.Start(new ProcessStartInfo(ShortcutLibrary.Folder) { UseShellExecute = true });
        };
        var reset = new MenuItem { Header = "Restore default settings…" };
        reset.Click += (_, _) => ResetSettings();
        backup.Items.Add(export);
        backup.Items.Add(import);
        backup.Items.Add(new Separator());
        backup.Items.Add(dataFolder);
        backup.Items.Add(shortcutLibrary);
        backup.Items.Add(reset);
        var diagnostics = new MenuItem { Header = "Diagnostics and recovery" };
        var openLogs = new MenuItem { Header = "Open diagnostic logs" };
        openLogs.Click += (_, _) =>
        {
            Directory.CreateDirectory(DiagnosticsService.LogsFolder);
            Process.Start(new ProcessStartInfo(DiagnosticsService.LogsFolder) { UseShellExecute = true });
        };
        var exportDiagnostics = new MenuItem { Header = "Export diagnostic package…" };
        exportDiagnostics.Click += (_, _) => ExportDiagnostics();
        var resetPositions = new MenuItem { Header = "Reset all bar positions" };
        resetPositions.Click += (_, _) => ResetAllPositions();
        var restart = new MenuItem { Header = "Restart Home Bar" };
        restart.Click += (_, _) => RestartApplication();
        diagnostics.Items.Add(openLogs);
        diagnostics.Items.Add(exportDiagnostics);
        diagnostics.Items.Add(new Separator());
        diagnostics.Items.Add(resetPositions);
        diagnostics.Items.Add(restart);
        var checkUpdates = new MenuItem { Header = "Check for updates…" };
        checkUpdates.Click += async (_, _) => await CheckForUpdatesAsync(true);
        var close = new MenuItem { Header = "Close" };
        close.Click += (_, _) => AppHost.ExitAll();
        menu.Items.Add(add);
        menu.Items.Add(clear);
        menu.Items.Add(new Separator());
        menu.Items.Add(locked);
        menu.Items.Add(position);
        menu.Items.Add(sort);
        menu.Items.Add(ai);
        menu.Items.Add(bars);
        menu.Items.Add(settings);
        menu.Items.Add(shortcuts);
        menu.Items.Add(backup);
        menu.Items.Add(diagnostics);
        menu.Items.Add(checkUpdates);
        menu.Items.Add(new Separator());
        menu.Items.Add(close);
        menu.PlacementTarget = sender as UIElement;
        menu.IsOpen = true;
    }

    private void SetEdge(string edge)
    {
        _settings.Edge = edge;
        ApplySettings();
    }

    private void AddFile()
    {
        var picker = new OpenFileDialog { Title = "Add to Home Bar", Filter = "All files|*.*" };
        if (picker.ShowDialog(this) == true) AddPath(picker.FileName);
    }

    private void AddFolder()
    {
        var picker = new OpenFolderDialog { Title = "Add folder to Home Bar" };
        if (picker.ShowDialog(this) == true) AddPath(picker.FolderName);
    }

    private void AddPath(string path)
    {
        var storedPath = ShortcutLibrary.ImportIfShortcut(path);
        if (_settings.Items.Any(x => string.Equals(x.Path, storedPath, StringComparison.OrdinalIgnoreCase))) return;
        _settings.Items.Add(new PinnedItem
        {
            Name = Directory.Exists(path) ? new DirectoryInfo(path).Name : Path.GetFileNameWithoutExtension(path),
            Path = storedPath
        });
        SaveAndRefresh();
    }

    private void ApplySettings()
    {
        _hideTimer.Stop();
        var vertical = _settings.Edge is "Left" or "Right";
        if (vertical)
            Width = _settings.Height;
        else
            Height = _settings.Height;

        var handleSize = Math.Max(18, Math.Min(42, _settings.Height - 8));
        DragHandle.Width = DragHandle.Height = handleSize;
        DragHandleText.FontSize = Math.Max(10, handleSize - 16);
        MenuButton.Width = MenuButton.Height = handleSize;
        MenuButtonText.FontSize = Math.Max(10, handleSize - 16);

        Topmost = _settings.AlwaysOnTop;
        ConfigureOrientation(vertical);
        ItemsPanel.HorizontalAlignment = vertical ? HorizontalAlignment.Center : _settings.Alignment switch
        {
            "Left" => HorizontalAlignment.Left,
            "Right" => HorizontalAlignment.Right,
            _ => HorizontalAlignment.Center
        };
        ItemsPanel.VerticalAlignment = !vertical ? VerticalAlignment.Center : _settings.Alignment switch
        {
            "Left" => VerticalAlignment.Top,
            "Right" => VerticalAlignment.Bottom,
            _ => VerticalAlignment.Center
        };
        var light = _settings.Theme == "Light" ||
                    (_settings.Theme == "System" && IsSystemLightTheme());
        var text = SystemParameters.HighContrast
            ? SystemColors.WindowTextColor
            : ParseColor(_settings.TextColor,
            light ? Color.FromRgb(28, 28, 30) : Color.FromRgb(245, 245, 245));
        Application.Current.Resources["TextBrush"] = new SolidColorBrush(text);
        Application.Current.Resources["MutedTextBrush"] = new SolidColorBrush(
            Color.FromArgb(180, text.R, text.G, text.B));
        var menuColor = ParseColor(_settings.MenuColor, Color.FromArgb(255, 43, 43, 48));
        Application.Current.Resources["MenuBrush"] = new SolidColorBrush(menuColor);
        Application.Current.Resources["MenuTextBrush"] = new SolidColorBrush(text);
        Application.Current.Resources["MenuHoverBrush"] = new SolidColorBrush(
            Blend(menuColor, text, 0.16));
        Application.Current.Resources["MenuBorderBrush"] = new SolidColorBrush(
            Blend(menuColor, text, 0.32));
        var fallback = light ? Color.FromRgb(245, 245, 247) : Color.FromRgb(31, 31, 35);
        var background = SystemParameters.HighContrast
            ? SystemColors.WindowColor
            : ParseColor(_settings.BackgroundColor, fallback);
        Background = new SolidColorBrush(_settings.Transparency == "Opaque"
            ? Color.FromRgb(background.R, background.G, background.B)
            : Color.FromArgb(
                (byte)Math.Clamp((int)Math.Round(_settings.BarOpacity * 2.55), 1, 255),
                background.R, background.G, background.B));
        Application.Current.Resources["SurfaceBrush"] = Background;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            if (HwndSource.FromHwnd(hwnd)?.CompositionTarget is { } target)
                target.BackgroundColor = Colors.Transparent;
            WindowsTheme.Apply(hwnd, _settings.Transparency, !light);
        }
        ConfigureGlobalHotkey(hwnd);
        AppHost.Save();
        SyncStartupShortcut();
        RenderItems();
        _appBar?.Register(_settings.Edge, _settings.Height, _settings.MonitorDeviceName);
        RecordActivity();
    }

    private void ConfigureGlobalHotkey(IntPtr hwnd)
    {
        if (_hotkeyRegistered)
        {
            UnregisterHotKey(hwnd, HotkeyId);
            _hotkeyRegistered = false;
        }
        if (_settings.GlobalHotkeyEnabled)
            _hotkeyRegistered = RegisterHotKey(hwnd, HotkeyId, 0x0001 | 0x0002, 0x20);
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            AppHost.ShowSearch();
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            AppHost.ShowSearch();
            e.Handled = true;
            return;
        }
        if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Alt)) return;
        var number = e.SystemKey switch
        {
            Key.D1 or Key.NumPad1 => 1, Key.D2 or Key.NumPad2 => 2, Key.D3 or Key.NumPad3 => 3,
            Key.D4 or Key.NumPad4 => 4, Key.D5 or Key.NumPad5 => 5, Key.D6 or Key.NumPad6 => 6,
            Key.D7 or Key.NumPad7 => 7, Key.D8 or Key.NumPad8 => 8, Key.D9 or Key.NumPad9 => 9,
            _ => 0
        };
        var item = _settings.Items.Where(x => !x.IsSeparator).ElementAtOrDefault(number - 1);
        if (item is not null)
        {
            Process.Start(new ProcessStartInfo(item.Path) { UseShellExecute = true });
            e.Handled = true;
        }
    }

    private void ConfigureOrientation(bool vertical)
    {
        if (vertical)
        {
            DockPanel.SetDock(HomeArea, Dock.Top);
            DockPanel.SetDock(MenuArea, Dock.Bottom);
            HomeArea.Orientation = Orientation.Vertical;
            MenuArea.Orientation = Orientation.Vertical;
            ItemsPanel.Orientation = Orientation.Vertical;
            HomeSeparator.Width = Math.Max(10, _settings.Height - 16);
            HomeSeparator.Height = 1;
            HomeSeparator.Margin = new Thickness(0, 0, 0, 6);
            DragHandle.Margin = new Thickness(0, 2, 0, 6);
            ItemsScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            ItemsScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
            BarLayout.Margin = new Thickness(2, 4, 2, 4);
        }
        else
        {
            DockPanel.SetDock(HomeArea, Dock.Left);
            DockPanel.SetDock(MenuArea, Dock.Right);
            HomeArea.Orientation = Orientation.Horizontal;
            MenuArea.Orientation = Orientation.Horizontal;
            ItemsPanel.Orientation = Orientation.Horizontal;
            HomeSeparator.Width = 1;
            HomeSeparator.Height = Math.Max(10, _settings.Height - 16);
            HomeSeparator.Margin = new Thickness(0, 0, 6, 0);
            DragHandle.Margin = new Thickness(2, 0, 6, 0);
            ItemsScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden;
            ItemsScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            BarLayout.Margin = new Thickness(4, 2, 4, 2);
        }
    }

    private void Bar_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_settings.Locked || FindParent<Button>(e.OriginalSource as DependencyObject) is not null) return;
        _dragStart = e.GetPosition(this);
        _dragArmed = true;
        BarLayout.CaptureMouse();
    }

    private void Bar_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragArmed || e.LeftButton != MouseButtonState.Pressed) return;
        var current = e.GetPosition(this);
        if (!_dragging &&
            (Math.Abs(current.X - _dragStart.X) > SystemParameters.MinimumHorizontalDragDistance ||
             Math.Abs(current.Y - _dragStart.Y) > SystemParameters.MinimumVerticalDragDistance))
        {
            _dragging = true;
            Cursor = Cursors.SizeAll;
        }
    }

    private void Bar_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragArmed) return;
        BarLayout.ReleaseMouseCapture();
        _dragArmed = false;
        Cursor = Cursors.Arrow;
        if (!_dragging) return;
        _dragging = false;

        var pointer = System.Windows.Forms.Cursor.Position;
        var screen = System.Windows.Forms.Screen.FromPoint(pointer).Bounds;
        var distances = new Dictionary<string, int>
        {
            ["Left"] = Math.Abs(pointer.X - screen.Left),
            ["Right"] = Math.Abs(screen.Right - pointer.X),
            ["Top"] = Math.Abs(pointer.Y - screen.Top),
            ["Bottom"] = Math.Abs(screen.Bottom - pointer.Y)
        };
        _settings.MonitorDeviceName = System.Windows.Forms.Screen.FromPoint(pointer).DeviceName;
        SetEdge(distances.MinBy(x => x.Value).Key);
        e.Handled = true;
    }

    private static T? FindParent<T>(DependencyObject? child) where T : DependencyObject
    {
        while (child is not null)
        {
            if (child is T match) return match;
            child = VisualTreeHelper.GetParent(child);
        }
        return null;
    }

    private static bool IsSystemLightTheme()
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return (key?.GetValue("AppsUseLightTheme") as int? ?? 0) != 0;
    }

    private static Color ParseColor(string value, Color fallback)
    {
        try { return (Color)ColorConverter.ConvertFromString(value); }
        catch { return fallback; }
    }

    private static Color Blend(Color background, Color foreground, double amount) =>
        Color.FromArgb(255,
            (byte)Math.Round(background.R * (1 - amount) + foreground.R * amount),
            (byte)Math.Round(background.G * (1 - amount) + foreground.G * amount),
            (byte)Math.Round(background.B * (1 - amount) + foreground.B * amount));

    private void ApplyMenuColors(ContextMenu menu)
    {
        var menuColor = ParseColor(_settings.MenuColor, Color.FromArgb(240, 43, 43, 48));
        var textColor = ParseColor(_settings.TextColor, Colors.White);
        menu.Background = new SolidColorBrush(menuColor);
        menu.Foreground = new SolidColorBrush(textColor);
    }

    private void TrackPopup(ContextMenu menu)
    {
        menu.Opened += (_, _) =>
        {
            _popupOpen = true;
            _hideTimer.Stop();
            RevealBar();
        };
        menu.Closed += (_, _) =>
        {
            _popupOpen = false;
            StartHideTimer();
        };
    }

    private void ShowFolderFlyout(Button owner, string path)
    {
        var flyout = new ContextMenu();
        ApplyMenuColors(flyout);
        TrackPopup(flyout);
        var openFolder = new MenuItem { Header = "Open folder", Tag = path };
        openFolder.Click += (_, _) => Process.Start(
            new ProcessStartInfo(path) { UseShellExecute = true });
        flyout.Items.Add(openFolder);
        flyout.Items.Add(new Separator());
        try
        {
            foreach (var child in Directory.EnumerateFileSystemEntries(path)
                         .OrderByDescending(Directory.Exists)
                         .ThenBy(x => Path.GetFileName(x), StringComparer.CurrentCultureIgnoreCase)
                         .Take(40))
            {
                var entry = new MenuItem
                {
                    Header = Path.GetFileName(child),
                    Tag = child,
                    ToolTip = child
                };
                entry.Click += (_, _) => Process.Start(
                    new ProcessStartInfo((string)entry.Tag) { UseShellExecute = true });
                flyout.Items.Add(entry);
            }
            if (flyout.Items.Count == 2)
                flyout.Items.Add(new MenuItem { Header = "(Empty folder)", IsEnabled = false });
        }
        catch (Exception ex)
        {
            flyout.Items.Add(new MenuItem { Header = $"Folder unavailable: {ex.Message}", IsEnabled = false });
        }
        flyout.PlacementTarget = owner;
        flyout.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        flyout.IsOpen = true;
    }

    private void RecordActivity()
    {
        _lastActivity = DateTime.Now;
        BeginAnimation(OpacityProperty, null);
        if (Opacity < 1) Opacity = 1;
        ItemsPanel.Opacity = 1;
        HomeArea.Opacity = 1;
        MenuArea.Opacity = 1;
        BarLayout.RenderTransform = Transform.Identity;
        HomeArea.Visibility = Visibility.Visible;
        foreach (FrameworkElement element in ItemsPanel.Children.OfType<FrameworkElement>())
            if (element.Tag is PinnedItem { IsSeparator: true }) element.Visibility = Visibility.Visible;
    }

    private void CheckScreenProtection()
    {
        if (!_settings.ScreenProtection)
        {
            Opacity = 1;
            ItemsPanel.Opacity = 1;
            HomeArea.Opacity = 1;
            MenuArea.Opacity = 1;
            return;
        }
        if (DateTime.Now - _lastActivity >= TimeSpan.FromMinutes(_settings.ScreenProtectionDelayMinutes))
        {
            var idle = DateTime.Now - _lastActivity;
            var target = _settings.ScreenProtectionDimPercent / 100d;
            if (_settings.AdaptiveDimming)
                target = Math.Max(0.1, target - Math.Min(0.2, idle.TotalMinutes / 120d));
            Opacity = _settings.KeepIconColors ? 1 : target;
            ItemsPanel.Opacity = 1;
            HomeArea.Opacity = _settings.KeepIconColors ? target : 1;
            MenuArea.Opacity = _settings.KeepIconColors ? target : 1;
            var shift = _settings.ScreenProtectionShiftPixels;
            if (shift > 0)
            {
                var phase = (int)(DateTime.Now.TimeOfDay.TotalSeconds / 30) % 4;
                BarLayout.RenderTransform = new TranslateTransform(
                    phase is 0 or 3 ? -shift : shift,
                    phase < 2 ? -shift : shift);
            }
            if (_settings.HideStaticWhenDimmed)
            {
                HomeArea.Visibility = Visibility.Collapsed;
                foreach (FrameworkElement element in ItemsPanel.Children.OfType<FrameworkElement>())
                    if (element.Tag is PinnedItem { IsSeparator: true }) element.Visibility = Visibility.Collapsed;
            }
        }
    }

    private void CreateShortcut(string folder, bool desktop)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var shortcutPath = Path.Combine(folder, "Home Bar.lnk");
            var shellType = Type.GetTypeFromProgID("WScript.Shell")
                ?? throw new InvalidOperationException("Windows shortcut service is unavailable.");
            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            shortcut.TargetPath = Environment.ProcessPath!;
            shortcut.WorkingDirectory = AppContext.BaseDirectory;
            shortcut.IconLocation = $"{Environment.ProcessPath},0";
            shortcut.Description = "Home Bar for Windows 11";
            shortcut.Save();
            MessageBox.Show(
                desktop
                    ? "A Home Bar icon was added to your Desktop. You can copy it or right-click it to pin Home Bar."
                    : "Home Bar was added to the Windows Start menu.",
                "Home Bar", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Home Bar couldn't create the shortcut.\n\n{ex.Message}",
                "Home Bar", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SyncStartupShortcut()
    {
        var startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        var path = Path.Combine(startup, "Home Bar.lnk");
        try
        {
            if (_settings.StartWithWindows)
                SaveShortcut(path);
            else if (File.Exists(path))
                File.Delete(path);
        }
        catch { }
    }

    private static void SaveShortcut(string shortcutPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(shortcutPath)!);
        var shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException("Windows shortcut service is unavailable.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = Environment.ProcessPath!;
        shortcut.WorkingDirectory = AppContext.BaseDirectory;
        shortcut.IconLocation = $"{Environment.ProcessPath},0";
        shortcut.Description = "Home Bar for Windows 11";
        shortcut.Save();
    }

    private void ShowAiLauncher(string? prompt = null)
    {
        if (!_settings.AiLauncherEnabled) return;
        new AiLauncherWindow(_settings, prompt) { Owner = this }.ShowDialog();
    }

    private void AiLauncher_Click(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging) ShowAiLauncher();
    }

    private void ExportSettings()
    {
        var picker = new SaveFileDialog
        {
            Title = "Export Home Bar settings",
            Filter = "Home Bar settings|*.homebar.json|JSON files|*.json",
            FileName = $"HomeBar-backup-{DateTime.Now:yyyy-MM-dd}.homebar.json"
        };
        if (picker.ShowDialog(this) != true) return;
        try
        {
            _store.Export(picker.FileName, AppHost.Settings);
            MessageBox.Show("Home Bar settings were exported successfully.", "Home Bar");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Settings could not be exported.\n\n{ex.Message}", "Home Bar");
        }
    }

    private void ImportSettings()
    {
        var picker = new OpenFileDialog
        {
            Title = "Import Home Bar settings",
            Filter = "Home Bar settings|*.homebar.json;*.json|All files|*.*"
        };
        if (picker.ShowDialog(this) != true) return;
        try
        {
            AppHost.Import(_store.Import(picker.FileName));
            MessageBox.Show("Settings were imported and applied.", "Home Bar");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Settings could not be imported.\n\n{ex.Message}", "Home Bar");
        }
    }

    private void ResetSettings()
    {
        if (MessageBox.Show("Restore all Home Bar settings and items to their defaults?",
                "Home Bar", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        var replacement = SettingsStore.NewBarSettings(_settings.Name);
        replacement.Id = _settings.Id;
        AppHost.ReplaceBar(_settings, replacement);
        _settings = replacement;
        ApplySettings();
    }

    private async Task CheckForUpdatesAsync(bool showCurrent)
    {
        try
        {
            var update = await UpdateService.CheckAsync();
            if (update is not null && update.Version > AppVersion.Current)
            {
                if (MessageBox.Show(
                        $"Home Bar {update.Version} is available.\n\nDownload and install it now? " +
                        "Home Bar will close and restart automatically.",
                        "Home Bar update", MessageBoxButton.YesNo, MessageBoxImage.Information)
                    == MessageBoxResult.Yes)
                {
                    var installer = await UpdateService.DownloadInstallerAsync(update);
                    Process.Start(new ProcessStartInfo(installer)
                    {
                        UseShellExecute = true,
                        Arguments = "/SILENT /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS"
                    });
                    AppHost.ExitAll();
                }
            }
            else if (showCurrent)
            {
                MessageBox.Show("You are using the latest available version.",
                    "Home Bar update", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            if (showCurrent)
                MessageBox.Show($"Home Bar could not check for updates.\n\n{ex.Message}",
                    "Home Bar update", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ExportDiagnostics()
    {
        var picker = new SaveFileDialog
        {
            Title = "Export Home Bar diagnostics",
            Filter = "ZIP archive|*.zip",
            FileName = $"HomeBar-Diagnostics-{DateTime.Now:yyyy-MM-dd}.zip"
        };
        if (picker.ShowDialog(this) != true) return;
        try
        {
            DiagnosticsService.Export(picker.FileName, AppHost.Settings);
            MessageBox.Show("The diagnostic package was exported. Pinned paths are redacted.",
                "Home Bar", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            DiagnosticsService.Log("Diagnostic export failed.", ex);
            MessageBox.Show($"Diagnostics could not be exported.\n\n{ex.Message}", "Home Bar");
        }
    }

    private void ResetAllPositions()
    {
        var primary = System.Windows.Forms.Screen.PrimaryScreen?.DeviceName ?? "";
        foreach (var bar in AppHost.Settings.Bars)
        {
            bar.MonitorDeviceName = primary;
            bar.Edge = "Top";
        }
        AppHost.Save();
        foreach (MainWindow window in Application.Current.Windows.OfType<MainWindow>())
            window.ApplySettings();
    }

    private void RestartApplication()
    {
        DiagnosticsService.Log("User requested application restart.");
        Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true });
        AppHost.ExitAll();
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hwnd, int id);

    private void StartHideTimer()
    {
        if (!_settings.AutoHide || _popupOpen) return;
        _hideTimer.Interval = TimeSpan.FromMilliseconds(_settings.AutoHideDelay);
        _hideTimer.Start();
    }

    private void CollapseBar()
    {
        _hideTimer.Stop();
        if (!_settings.AutoHide || IsMouseOver || _popupOpen) return;
        void Collapse() =>
            _appBar?.Register(_settings.Edge, _settings.RevealThickness, _settings.MonitorDeviceName);
        if (_settings.ReducedMotion || _settings.AutoHideAnimationMs == 0)
        {
            Collapse();
            return;
        }
        var animation = new DoubleAnimation(1, 0.12,
            TimeSpan.FromMilliseconds(_settings.AutoHideAnimationMs));
        animation.Completed += (_, _) =>
        {
            Collapse();
            BeginAnimation(OpacityProperty, null);
            Opacity = 1;
        };
        BeginAnimation(OpacityProperty, animation);
    }

    private void RevealBar()
    {
        _hideTimer.Stop();
        if (_settings.AutoHide)
        {
            _appBar?.Register(_settings.Edge, _settings.Height, _settings.MonitorDeviceName);
            if (!_settings.ReducedMotion && _settings.AutoHideAnimationMs > 0)
                BeginAnimation(OpacityProperty, new DoubleAnimation(0.2, 1,
                    TimeSpan.FromMilliseconds(_settings.AutoHideAnimationMs)));
        }
    }

    private void SaveAndRefresh()
    {
        AppHost.Save();
        RenderItems();
    }
}
