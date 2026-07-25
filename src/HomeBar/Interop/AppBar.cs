using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace HomeBar.Interop;

internal sealed class AppBar : IDisposable
{
    private const int AbmNew = 0x00000000;
    private const int AbmRemove = 0x00000001;
    private const int AbmQueryPos = 0x00000002;
    private const int AbmSetPos = 0x00000003;
    private const int AbeLeft = 0;
    private const int AbeTop = 1;
    private const int AbeRight = 2;
    private const int AbeBottom = 3;
    private readonly Window _window;
    private bool _registered;

    public AppBar(Window window) => _window = window;

    public void Register(string edge, int logicalHeight, string monitorDeviceName = "")
    {
        var hwnd = new WindowInteropHelper(_window).Handle;
        var data = NewData(hwnd);
        if (!_registered)
        {
            SHAppBarMessage(AbmNew, ref data);
            _registered = true;
        }

        var screen = System.Windows.Forms.Screen.AllScreens.FirstOrDefault(x =>
                         string.Equals(x.DeviceName, monitorDeviceName, StringComparison.OrdinalIgnoreCase))
                     ?? System.Windows.Forms.Screen.PrimaryScreen
                     ?? System.Windows.Forms.Screen.AllScreens[0];
        var bounds = screen.Bounds;
        var dpi = GetDpiForWindow(hwnd);
        var thickness = (int)Math.Round(logicalHeight * dpi / 96d);
        var isBottom = edge.Equals("Bottom", StringComparison.OrdinalIgnoreCase);
        var isLeft = edge.Equals("Left", StringComparison.OrdinalIgnoreCase);
        var isRight = edge.Equals("Right", StringComparison.OrdinalIgnoreCase);

        data.uEdge = (uint)(isLeft ? AbeLeft : isRight ? AbeRight : isBottom ? AbeBottom : AbeTop);
        data.rc.left = isRight ? bounds.Right - thickness : bounds.Left;
        data.rc.right = isLeft ? bounds.Left + thickness : bounds.Right;
        data.rc.top = isBottom ? bounds.Bottom - thickness : bounds.Top;
        data.rc.bottom = isBottom ? bounds.Bottom : isLeft || isRight ? bounds.Bottom : bounds.Top + thickness;
        SHAppBarMessage(AbmQueryPos, ref data);

        if (isLeft)
            data.rc.right = data.rc.left + thickness;
        else if (isRight)
            data.rc.left = data.rc.right - thickness;
        else if (isBottom)
            data.rc.top = data.rc.bottom - thickness;
        else
            data.rc.bottom = data.rc.top + thickness;

        SHAppBarMessage(AbmSetPos, ref data);
        SetWindowPos(hwnd, new IntPtr(-1), data.rc.left, data.rc.top,
            data.rc.right - data.rc.left, data.rc.bottom - data.rc.top,
            0x0010 | 0x0040);
    }

    public void Dispose()
    {
        if (!_registered) return;
        var data = NewData(new WindowInteropHelper(_window).Handle);
        SHAppBarMessage(AbmRemove, ref data);
        _registered = false;
    }

    private static AppBarData NewData(IntPtr hwnd) => new()
    {
        cbSize = Marshal.SizeOf<AppBarData>(),
        hWnd = hwnd
    };

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int left, top, right, bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public int cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public Rect rc;
        public IntPtr lParam;
    }

    [DllImport("shell32.dll")] private static extern uint SHAppBarMessage(uint message, ref AppBarData data);
    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
}
