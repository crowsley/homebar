using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using HomeBar.Models;
using ComboBox = System.Windows.Controls.ComboBox;
using ComboBoxItem = System.Windows.Controls.ComboBoxItem;
using TextBox = System.Windows.Controls.TextBox;

namespace HomeBar;

public partial class SettingsWindow : Window
{
    private readonly BarSettings _settings;
    private readonly Action _apply;
    private bool _loading = true;

    public SettingsWindow(BarSettings settings, Action apply)
    {
        InitializeComponent();
        _settings = settings;
        _apply = apply;
        BarNameBox.Text = settings.Name;
        foreach (var screen in System.Windows.Forms.Screen.AllScreens)
            MonitorBox.Items.Add(new ComboBoxItem
            {
                Content = screen.Primary ? $"{screen.DeviceName} (Primary)" : screen.DeviceName,
                Tag = screen.DeviceName
            });
        foreach (ComboBoxItem item in MonitorBox.Items)
            if (string.Equals(item.Tag?.ToString(), settings.MonitorDeviceName, StringComparison.OrdinalIgnoreCase))
                MonitorBox.SelectedItem = item;
        if (MonitorBox.SelectedIndex < 0)
            MonitorBox.SelectedIndex = System.Windows.Forms.Screen.AllScreens.ToList().FindIndex(x => x.Primary);
        Select(EdgeBox, settings.Edge);
        OrderBox.SelectedIndex = settings.ReverseOrder ? 1 : 0;
        Select(AlignmentBox, settings.Alignment);
        Select(ThemeBox, settings.Theme);
        Select(TransparencyBox, settings.Transparency);
        OpacityBox.Value = settings.BarOpacity;
        BackgroundColorBox.Text = settings.BackgroundColor;
        MenuColorBox.Text = settings.MenuColor;
        TextColorBox.Text = settings.TextColor;
        HeightBox.Value = settings.Height;
        TopmostBox.IsChecked = settings.AlwaysOnTop;
        IconSizeBox.Value = settings.IconSize;
        MarginBox.Value = settings.HorizontalMargin;
        VerticalMarginBox.Value = settings.VerticalMargin;
        SeparatorWidthBox.Value = settings.SeparatorWidth;
        Select(SeparatorStyleBox, settings.SeparatorStyle);
        LabelsBox.IsChecked = settings.ShowLabels;
        TooltipsBox.IsChecked = settings.ShowTooltips;
        KeepIconColorsBox.IsChecked = settings.KeepIconColors;
        LockedBox.IsChecked = settings.Locked;
        AutoHideBox.IsChecked = settings.AutoHide;
        AutoHideDelayBox.Value = settings.AutoHideDelay;
        AutoHideAnimationBox.Value = settings.AutoHideAnimationMs;
        RevealThicknessBox.Value = settings.RevealThickness;
        JumpListBox.Value = settings.JumpListCount;
        ScreenProtectionBox.IsChecked = settings.ScreenProtection;
        ProtectionDelayBox.Value = settings.ScreenProtectionDelayMinutes;
        ProtectionDimBox.Value = settings.ScreenProtectionDimPercent;
        ProtectionShiftBox.Value = settings.ScreenProtectionShiftPixels;
        AdaptiveDimmingBox.IsChecked = settings.AdaptiveDimming;
        HideStaticBox.IsChecked = settings.HideStaticWhenDimmed;
        StartWithWindowsBox.IsChecked = settings.StartWithWindows;
        StartupDelayBox.Value = settings.StartupDelaySeconds;
        RestartAfterCrashBox.IsChecked = settings.RestartAfterCrash;
        GlobalHotkeyBox.IsChecked = settings.GlobalHotkeyEnabled;
        TouchModeBox.IsChecked = settings.TouchMode;
        ReducedMotionBox.IsChecked = settings.ReducedMotion;
        AiEnabledBox.IsChecked = settings.AiLauncherEnabled;
        Select(AiProviderBox, settings.AiProvider);
        AiPrefixBox.Text = settings.AiPromptPrefix;
        CustomAiNameBox.Text = settings.CustomAiName;
        CustomAiUrlBox.Text = settings.CustomAiUrl;
        _loading = false;
    }

    private void Apply_Click(object sender, RoutedEventArgs e) => Save();

    private void ResetPage_Click(object sender, RoutedEventArgs e)
    {
        var defaults = HomeBar.Services.SettingsStore.NewBarSettings(_settings.Name);
        switch (Tabs.SelectedIndex)
        {
            case 0:
                Select(EdgeBox, defaults.Edge);
                OrderBox.SelectedIndex = 0;
                Select(AlignmentBox, defaults.Alignment);
                HeightBox.Value = defaults.Height;
                TopmostBox.IsChecked = defaults.AlwaysOnTop;
                Select(ThemeBox, defaults.Theme);
                Select(TransparencyBox, defaults.Transparency);
                OpacityBox.Value = defaults.BarOpacity;
                BackgroundColorBox.Text = defaults.BackgroundColor;
                MenuColorBox.Text = defaults.MenuColor;
                TextColorBox.Text = defaults.TextColor;
                break;
            case 1:
                IconSizeBox.Value = defaults.IconSize;
                MarginBox.Value = defaults.HorizontalMargin;
                VerticalMarginBox.Value = defaults.VerticalMargin;
                SeparatorWidthBox.Value = defaults.SeparatorWidth;
                Select(SeparatorStyleBox, defaults.SeparatorStyle);
                LabelsBox.IsChecked = defaults.ShowLabels;
                TooltipsBox.IsChecked = defaults.ShowTooltips;
                KeepIconColorsBox.IsChecked = defaults.KeepIconColors;
                LockedBox.IsChecked = defaults.Locked;
                break;
            case 2:
                AutoHideBox.IsChecked = defaults.AutoHide;
                AutoHideDelayBox.Value = defaults.AutoHideDelay;
                AutoHideAnimationBox.Value = defaults.AutoHideAnimationMs;
                RevealThicknessBox.Value = defaults.RevealThickness;
                break;
            case 3:
                ScreenProtectionBox.IsChecked = defaults.ScreenProtection;
                ProtectionDelayBox.Value = defaults.ScreenProtectionDelayMinutes;
                ProtectionDimBox.Value = defaults.ScreenProtectionDimPercent;
                ProtectionShiftBox.Value = defaults.ScreenProtectionShiftPixels;
                AdaptiveDimmingBox.IsChecked = defaults.AdaptiveDimming;
                HideStaticBox.IsChecked = defaults.HideStaticWhenDimmed;
                StartWithWindowsBox.IsChecked = defaults.StartWithWindows;
                StartupDelayBox.Value = defaults.StartupDelaySeconds;
                RestartAfterCrashBox.IsChecked = defaults.RestartAfterCrash;
                GlobalHotkeyBox.IsChecked = defaults.GlobalHotkeyEnabled;
                TouchModeBox.IsChecked = defaults.TouchMode;
                ReducedMotionBox.IsChecked = defaults.ReducedMotion;
                break;
            case 4:
                AiEnabledBox.IsChecked = defaults.AiLauncherEnabled;
                Select(AiProviderBox, defaults.AiProvider);
                AiPrefixBox.Text = defaults.AiPromptPrefix;
                CustomAiNameBox.Text = defaults.CustomAiName;
                CustomAiUrlBox.Text = defaults.CustomAiUrl;
                break;
        }
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        Save();
        DialogResult = true;
    }

    private void Save()
    {
        _settings.Name = string.IsNullOrWhiteSpace(BarNameBox.Text) ? "Home" : BarNameBox.Text.Trim();
        _settings.MonitorDeviceName = (MonitorBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "";
        _settings.Edge = Value(EdgeBox);
        _settings.ReverseOrder = OrderBox.SelectedIndex == 1;
        _settings.Alignment = Value(AlignmentBox);
        _settings.Theme = Value(ThemeBox);
        _settings.Transparency = Value(TransparencyBox);
        _settings.BarOpacity = OpacityBox.Value;
        _settings.BackgroundColor = Color(BackgroundColorBox.Text, "#1F1F23");
        _settings.MenuColor = Color(MenuColorBox.Text, "#F02B2B30");
        _settings.TextColor = Color(TextColorBox.Text, "#F5F5F5");
        _settings.Height = HeightBox.Value;
        _settings.AlwaysOnTop = TopmostBox.IsChecked == true;
        _settings.IconSize = IconSizeBox.Value;
        _settings.HorizontalMargin = MarginBox.Value;
        _settings.VerticalMargin = VerticalMarginBox.Value;
        _settings.SeparatorWidth = SeparatorWidthBox.Value;
        _settings.SeparatorStyle = string.IsNullOrWhiteSpace(Value(SeparatorStyleBox)) ? "Line" : Value(SeparatorStyleBox);
        _settings.ShowLabels = LabelsBox.IsChecked == true;
        _settings.ShowTooltips = TooltipsBox.IsChecked == true;
        _settings.KeepIconColors = KeepIconColorsBox.IsChecked == true;
        _settings.Locked = LockedBox.IsChecked == true;
        _settings.AutoHide = AutoHideBox.IsChecked == true;
        _settings.AutoHideDelay = AutoHideDelayBox.Value;
        _settings.AutoHideAnimationMs = AutoHideAnimationBox.Value;
        _settings.RevealThickness = RevealThicknessBox.Value;
        _settings.JumpListCount = JumpListBox.Value;
        _settings.ScreenProtection = ScreenProtectionBox.IsChecked == true;
        _settings.ScreenProtectionDelayMinutes = ProtectionDelayBox.Value;
        _settings.ScreenProtectionDimPercent = ProtectionDimBox.Value;
        _settings.ScreenProtectionShiftPixels = ProtectionShiftBox.Value;
        _settings.AdaptiveDimming = AdaptiveDimmingBox.IsChecked == true;
        _settings.HideStaticWhenDimmed = HideStaticBox.IsChecked == true;
        _settings.StartWithWindows = StartWithWindowsBox.IsChecked == true;
        _settings.StartupDelaySeconds = StartupDelayBox.Value;
        _settings.RestartAfterCrash = RestartAfterCrashBox.IsChecked == true;
        _settings.GlobalHotkeyEnabled = GlobalHotkeyBox.IsChecked == true;
        _settings.TouchMode = TouchModeBox.IsChecked == true;
        _settings.ReducedMotion = ReducedMotionBox.IsChecked == true;
        _settings.AiLauncherEnabled = AiEnabledBox.IsChecked == true;
        _settings.AiProvider = Value(AiProviderBox);
        _settings.AiPromptPrefix = AiPrefixBox.Text;
        _settings.CustomAiName = CustomAiNameBox.Text.Trim();
        _settings.CustomAiUrl = CustomAiUrlBox.Text.Trim();
        _apply();
    }

    private static string Color(string value, string fallback)
    {
        try
        {
            _ = System.Windows.Media.ColorConverter.ConvertFromString(value);
            return value.StartsWith('#') ? value : $"#{value}";
        }
        catch { return fallback; }
    }

    private static string Value(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";

    private static void Select(ComboBox box, string value)
    {
        foreach (ComboBoxItem item in box.Items)
            if (string.Equals(item.Content?.ToString(), value, StringComparison.OrdinalIgnoreCase))
                box.SelectedItem = item;
    }

    private void ThemeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || BackgroundColorBox is null) return;
        var theme = Value(ThemeBox);
        if (theme == "System")
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            theme = (key?.GetValue("AppsUseLightTheme") as int? ?? 0) != 0 ? "Light" : "Dark";
        }

        if (theme == "Light")
        {
            BackgroundColorBox.Text = "#F5F5F7";
            MenuColorBox.Text = "#FFF7F7F7";
            TextColorBox.Text = "#1C1C1E";
        }
        else
        {
            BackgroundColorBox.Text = "#1F1F23";
            MenuColorBox.Text = "#F02B2B30";
            TextColorBox.Text = "#F5F5F5";
        }
    }

    private void BackgroundColor_Click(object sender, RoutedEventArgs e) => PickColor(BackgroundColorBox);
    private void MenuColor_Click(object sender, RoutedEventArgs e) => PickColor(MenuColorBox);
    private void TextColor_Click(object sender, RoutedEventArgs e) => PickColor(TextColorBox);

    private static void PickColor(TextBox target)
    {
        using var picker = new System.Windows.Forms.ColorDialog
        {
            FullOpen = true,
            AnyColor = true,
            SolidColorOnly = false
        };
        try
        {
            var current = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(target.Text);
            picker.Color = System.Drawing.Color.FromArgb(current.R, current.G, current.B);
        }
        catch { }
        if (picker.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            target.Text = $"#{picker.Color.R:X2}{picker.Color.G:X2}{picker.Color.B:X2}";
    }

    private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch { }
        e.Handled = true;
    }
}
