using System.IO;
using System.IO.Compression;
using HomeBar.Models;

namespace HomeBar.Services;

internal static class DiagnosticsService
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HomeBar", "Logs");
    private static readonly string LogPath = Path.Combine(Folder, "homebar.log");

    public static string LogsFolder => Folder;

    public static void Log(string message, Exception? exception = null)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var line = $"{DateTimeOffset.Now:O} {message}";
            if (exception is not null) line += $"{Environment.NewLine}{exception}";
            File.AppendAllText(LogPath, $"{line}{Environment.NewLine}");
        }
        catch { }
    }

    public static void Export(string zipPath, AppSettings settings)
    {
        var temp = Path.Combine(Path.GetTempPath(), $"HomeBar-Diagnostics-{Guid.NewGuid():N}");
        Directory.CreateDirectory(temp);
        try
        {
            if (Directory.Exists(Folder))
                foreach (var file in Directory.EnumerateFiles(Folder))
                    File.Copy(file, Path.Combine(temp, Path.GetFileName(file)), true);
            File.WriteAllText(Path.Combine(temp, "system.txt"),
                $"Home Bar: {AppVersion.Current}{Environment.NewLine}" +
                $"Windows: {Environment.OSVersion}{Environment.NewLine}" +
                $".NET: {Environment.Version}{Environment.NewLine}" +
                $"Displays: {string.Join(", ", System.Windows.Forms.Screen.AllScreens.Select(x => $"{x.DeviceName} {x.Bounds}"))}");
            var sanitized = new AppSettings
            {
                SchemaVersion = settings.SchemaVersion,
                Bars = settings.Bars.Select(x => new BarSettings
                {
                    Id = x.Id, Name = x.Name, Edge = x.Edge, MonitorDeviceName = x.MonitorDeviceName,
                    Height = x.Height, Items = x.Items.Select(i => new PinnedItem
                    {
                        Id = i.Id, Name = i.Name, Path = "[redacted]", IsSeparator = i.IsSeparator
                    }).ToList()
                }).ToList()
            };
            File.WriteAllText(Path.Combine(temp, "configuration-summary.json"),
                System.Text.Json.JsonSerializer.Serialize(sanitized, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
            if (File.Exists(zipPath)) File.Delete(zipPath);
            ZipFile.CreateFromDirectory(temp, zipPath);
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { }
        }
    }
}
