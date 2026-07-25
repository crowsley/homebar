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

    public BarSettings Load()
    {
        try
        {
            return File.Exists(_path)
                ? JsonSerializer.Deserialize<BarSettings>(File.ReadAllText(_path), JsonOptions) ?? NewSettings()
                : NewSettings();
        }
        catch
        {
            return NewSettings();
        }
    }

    public void Save(BarSettings settings) =>
        File.WriteAllText(_path, JsonSerializer.Serialize(settings, JsonOptions));

    public void Export(string path, BarSettings settings) =>
        File.WriteAllText(path, JsonSerializer.Serialize(settings, JsonOptions));

    public BarSettings Import(string path) =>
        JsonSerializer.Deserialize<BarSettings>(File.ReadAllText(path), JsonOptions)
        ?? throw new InvalidDataException("The selected file does not contain valid Home Bar settings.");

    public static BarSettings NewSettings() => new()
    {
        Items =
        [
            new() { Name = "Home", Path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) },
            new() { Name = "Downloads", Path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads") }
        ]
    };
}
