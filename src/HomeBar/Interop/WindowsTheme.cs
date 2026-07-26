using System.Runtime.InteropServices;
namespace HomeBar.Interop;

internal static class WindowsTheme
{
    private const int AccentDisabled = 0;
    private const int WcaAccentPolicy = 19;
    private const int DwmwaSystemBackdropType = 38;

    public static void Apply(IntPtr hwnd, string mode, bool dark)
    {
        var darkMode = dark ? 1 : 0;
        DwmSetWindowAttribute(hwnd, 20, ref darkMode, sizeof(int));
        var cornerPreference = 1;
        DwmSetWindowAttribute(hwnd, 33, ref cornerPreference, sizeof(int));

        DisableLegacyAccent(hwnd);
        var backdrop = mode == "Glass" ? 3 : 1;
        DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref backdrop, sizeof(int));
        var margins = mode == "Opaque" ? new Margins() : new Margins(-1);
        DwmExtendFrameIntoClientArea(hwnd, ref margins);
    }

    private static void DisableLegacyAccent(IntPtr hwnd)
    {
        var accent = new AccentPolicy { AccentState = AccentDisabled };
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

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left, Right, Top, Bottom;
        public Margins(int value) => Left = Right = Top = Bottom = value;
    }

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

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

    [DllImport("user32.dll")]
    private static extern int SetWindowCompositionAttribute(
        IntPtr hwnd, ref WindowCompositionAttributeData data);
}
