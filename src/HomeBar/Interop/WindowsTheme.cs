using System.Runtime.InteropServices;
using System.Windows.Media;
using Color = System.Windows.Media.Color;

namespace HomeBar.Interop;

internal static class WindowsTheme
{
    private const int AccentDisabled = 0;
    private const int AccentTransparentGradient = 2;
    private const int AccentAcrylicBlurBehind = 4;
    private const int WcaAccentPolicy = 19;

    public static void Apply(IntPtr hwnd, string mode, Color color, int opacity, bool dark)
    {
        var darkMode = dark ? 1 : 0;
        DwmSetWindowAttribute(hwnd, 20, ref darkMode, sizeof(int));
        var cornerPreference = 1;
        DwmSetWindowAttribute(hwnd, 33, ref cornerPreference, sizeof(int));

        var accent = new AccentPolicy
        {
            AccentState = mode switch
            {
                "Transparent" => AccentTransparentGradient,
                "Glass" => AccentAcrylicBlurBehind,
                _ => AccentDisabled
            },
            AccentFlags = mode == "Glass" ? 2 : 0,
            GradientColor = ToAbgr(color, mode == "Glass"
                ? Math.Clamp(opacity * 2, 40, 210)
                : Math.Clamp((int)Math.Round(opacity * 2.55), 1, 254))
        };

        var size = Marshal.SizeOf<AccentPolicy>();
        var pointer = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(accent, pointer, false);
            var data = new WindowCompositionAttributeData
            {
                Attribute = WcaAccentPolicy,
                Data = pointer,
                SizeOfData = size
            };
            SetWindowCompositionAttribute(hwnd, ref data);
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }

    private static uint ToAbgr(Color color, int alpha) =>
        ((uint)alpha << 24) | ((uint)color.B << 16) | ((uint)color.G << 8) | color.R;

    [StructLayout(LayoutKind.Sequential)]
    private struct AccentPolicy
    {
        public int AccentState;
        public int AccentFlags;
        public uint GradientColor;
        public int AnimationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowCompositionAttributeData
    {
        public int Attribute;
        public IntPtr Data;
        public int SizeOfData;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(
        IntPtr hwnd, ref WindowCompositionAttributeData data);
}
