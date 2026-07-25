using System.Text.Json;
using System.IO;
using HomeBar.Models;

namespace HomeBar.Services;

public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _path;

    public SettingsStore()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HomeBar");
        Directory.CreateDirectory(folder);
        _path = Path.Combine(folder, "settings.json");
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(_path)) return NewSettings();
            var json = File.ReadAllText(_path);
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.TryGetProperty("Bars", out _))
                return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? NewSettings();

            var legacy = JsonSerializer.Deserialize<BarSettings>(json, JsonOptions);
            return legacy is null ? NewSettings() : new AppSettings { Bars = [legacy] };
        }
        catch
        {
            return NewSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        var temp = $"{_path}.tmp";
        var backup = $"{_path}.backup";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, JsonOptions));
        if (File.Exists(_path))
            File.Copy(_path, backup, true);
        File.Move(temp, _path, true);
    }

    public void Export(string path, AppSettings settings) =>
        File.WriteAllText(path, JsonSerializer.Serialize(settings, JsonOptions));

    public AppSettings Import(string path) =>
        JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOptions)
        ?? throw new InvalidDataException("The selected file does not contain valid Home Bar settings.");

    public static AppSettings NewSettings() => new() { Bars = [NewBarSettings()] };

    public static BarSettings NewBarSettings(string name = "Home") => new()
    {
        Name = name,
        Items =
        [
            new() { Name = "Home", Path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) },
            new() { Name = "Downloads", Path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads") }
        ]
    };
}
