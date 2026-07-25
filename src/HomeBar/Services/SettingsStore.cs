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
            return Validate(Deserialize(File.ReadAllText(_path)));
        }
        catch (Exception exception)
        {
            DiagnosticsService.Log("Primary settings could not be loaded; attempting backup recovery.", exception);
            try
            {
                var backup = $"{_path}.backup";
                if (File.Exists(backup))
                {
                    var recovered = Validate(Deserialize(File.ReadAllText(backup)));
                    Save(recovered);
                    DiagnosticsService.Log("Settings were recovered from the automatic backup.");
                    return recovered;
                }
            }
            catch (Exception backupException)
            {
                DiagnosticsService.Log("Settings backup recovery failed.", backupException);
            }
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

    private static AppSettings Deserialize(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.TryGetProperty("Bars", out _))
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? NewSettings();
        var legacy = JsonSerializer.Deserialize<BarSettings>(json, JsonOptions);
        return legacy is null ? NewSettings() : new AppSettings { Bars = [legacy] };
    }

    private static AppSettings Validate(AppSettings settings)
    {
        settings.SchemaVersion = 1;
        settings.Bars ??= [];
        if (settings.Bars.Count == 0) settings.Bars.Add(NewBarSettings());
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var bar in settings.Bars)
        {
            if (string.IsNullOrWhiteSpace(bar.Id)) bar.Id = Guid.NewGuid().ToString("N");
            if (string.IsNullOrWhiteSpace(bar.Name)) bar.Name = "Home";
            var original = bar.Name;
            var suffix = 2;
            while (!names.Add(bar.Name)) bar.Name = $"{original} {suffix++}";
            if (bar.Edge is not ("Top" or "Bottom" or "Left" or "Right")) bar.Edge = "Top";
            bar.Height = Math.Clamp(bar.Height, 48, 160);
            bar.IconSize = Math.Clamp(bar.IconSize, 16, 96);
            bar.BarOpacity = Math.Clamp(bar.BarOpacity, 20, 100);
            bar.AutoHideDelay = Math.Clamp(bar.AutoHideDelay, 100, 10000);
            bar.AutoHideAnimationMs = Math.Clamp(bar.AutoHideAnimationMs, 0, 2000);
            bar.RevealThickness = Math.Clamp(bar.RevealThickness, 1, 20);
            bar.Items ??= [];
            foreach (var item in bar.Items)
                if (string.IsNullOrWhiteSpace(item.Id)) item.Id = Guid.NewGuid().ToString("N");
        }
        return settings;
    }
}
