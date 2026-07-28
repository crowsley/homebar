namespace HomeBar.Models;

public sealed class AppSettings
{
    public int SchemaVersion { get; set; } = 1;
    public List<BarSettings> Bars { get; set; } = [];
}

public sealed class BarSettings
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Home";
    public string MonitorDeviceName { get; set; } = "";
    public string Edge { get; set; } = "Top";
    public int Height { get; set; } = 48;
    public string Alignment { get; set; } = "Center";
    public bool ReverseOrder { get; set; }
    public bool AlwaysOnTop { get; set; } = true;
    public bool Locked { get; set; }
    public int IconSize { get; set; } = 32;
    public int HorizontalMargin { get; set; } = 3;
    public int VerticalMargin { get; set; } = 4;
    public int SeparatorWidth { get; set; } = 16;
    public string SeparatorStyle { get; set; } = "Line";
    public bool ShowLabels { get; set; }
    public bool ShowTooltips { get; set; } = true;
    public bool KeepIconColors { get; set; } = true;
    public string Theme { get; set; } = "Dark";
    public string Transparency { get; set; } = "Glass";
    public int BarOpacity { get; set; } = 92;
    public string BackgroundColor { get; set; } = "#1F1F23";
    public string MenuColor { get; set; } = "#F02B2B30";
    public string TextColor { get; set; } = "#F5F5F5";
    public bool AutoHide { get; set; }
    public int AutoHideDelay { get; set; } = 800;
    public int AutoHideAnimationMs { get; set; } = 180;
    public int RevealThickness { get; set; } = 3;
    public int JumpListCount { get; set; } = 16;
    public bool ScreenProtection { get; set; }
    public int ScreenProtectionDelayMinutes { get; set; } = 5;
    public int ScreenProtectionDimPercent { get; set; } = 35;
    public bool AdaptiveDimming { get; set; } = true;
    public int ScreenProtectionShiftPixels { get; set; } = 2;
    public bool HideStaticWhenDimmed { get; set; }
    public bool AiLauncherEnabled { get; set; } = true;
    public string AiProvider { get; set; } = "ChatGPT";
    public string AiPromptPrefix { get; set; } = "";
    public string CustomAiName { get; set; } = "Custom AI";
    public string CustomAiUrl { get; set; } = "";
    public bool StartWithWindows { get; set; }
    public int StartupDelaySeconds { get; set; }
    public bool RestartAfterCrash { get; set; } = true;
    public bool GlobalHotkeyEnabled { get; set; } = true;
    public bool TouchMode { get; set; }
    public bool ReducedMotion { get; set; }
    public List<PinnedItem> Items { get; set; } = [];
}

public sealed class PinnedItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public bool IsSeparator { get; set; }
}
