using System.Drawing;
using System.IO;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace HomeBar.Services;

internal static class IconService
{
    public static ImageSource? ForPath(string path)
    {
        try
        {
            using var icon = Directory.Exists(path)
                ? Icon.ExtractAssociatedIcon(Environment.ProcessPath!)
                : Icon.ExtractAssociatedIcon(path);
            return icon is null ? null : Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle, System.Windows.Int32Rect.Empty, BitmapSizeOptions.FromWidthAndHeight(32, 32));
        }
        catch
        {
            return null;
        }
    }
}
