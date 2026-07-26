using System.IO;

namespace HomeBar.Services;

internal static class ShortcutLibrary
{
    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HomeBar",
        "Shortcuts");

    public static string ImportIfShortcut(string path)
    {
        if (!File.Exists(path) || !IsShortcut(path))
            return path;

        Directory.CreateDirectory(Folder);
        var fileName = Path.GetFileName(path);
        var destination = Path.Combine(Folder, fileName);

        if (string.Equals(
                Path.GetFullPath(path),
                Path.GetFullPath(destination),
                StringComparison.OrdinalIgnoreCase))
            return destination;

        if (File.Exists(destination))
        {
            if (FilesMatch(path, destination))
                return destination;

            var stem = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);
            var suffix = 2;
            do
            {
                destination = Path.Combine(Folder, $"{stem} {suffix++}{extension}");
            } while (File.Exists(destination));
        }

        File.Copy(path, destination);
        return destination;
    }

    private static bool IsShortcut(string path) =>
        Path.GetExtension(path) is { } extension &&
        (extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) ||
         extension.Equals(".url", StringComparison.OrdinalIgnoreCase));

    private static bool FilesMatch(string first, string second)
    {
        var firstInfo = new FileInfo(first);
        var secondInfo = new FileInfo(second);
        if (firstInfo.Length != secondInfo.Length) return false;

        using var firstStream = File.OpenRead(first);
        using var secondStream = File.OpenRead(second);
        for (var left = firstStream.ReadByte(); left >= 0; left = firstStream.ReadByte())
            if (left != secondStream.ReadByte()) return false;
        return secondStream.ReadByte() < 0;
    }
}
