using System.Windows;
using HomeBar.Models;
using HomeBar.Services;
using Application = System.Windows.Application;

namespace HomeBar;

public partial class App : Application
{
    private readonly SettingsStore _store = new();
    public AppSettings Settings { get; private set; } = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Settings = _store.Load();
        if (Settings.Bars.Count == 0) Settings.Bars.Add(SettingsStore.NewBarSettings());
        foreach (var bar in Settings.Bars.ToList()) ShowBar(bar);
    }

    public void Save() => _store.Save(Settings);

    public void CreateBar()
    {
        var number = Settings.Bars.Count + 1;
        var bar = SettingsStore.NewBarSettings($"Bar {number}");
        Settings.Bars.Add(bar);
        Save();
        ShowBar(bar);
    }

    public bool DeleteBar(MainWindow window, BarSettings bar)
    {
        if (Settings.Bars.Count <= 1) return false;
        Settings.Bars.Remove(bar);
        Save();
        window.Close();
        return true;
    }

    public void ReplaceBar(BarSettings oldBar, BarSettings newBar)
    {
        var index = Settings.Bars.IndexOf(oldBar);
        if (index >= 0) Settings.Bars[index] = newBar;
        Save();
    }

    public void Import(AppSettings settings)
    {
        Settings = settings;
        if (Settings.Bars.Count == 0) Settings.Bars.Add(SettingsStore.NewBarSettings());
        Save();
        foreach (Window window in Windows.Cast<Window>().ToList()) window.Close();
        foreach (var bar in Settings.Bars.ToList()) ShowBar(bar);
    }

    public void ExitAll()
    {
        Save();
        Shutdown();
    }

    private void ShowBar(BarSettings bar) =>
        new MainWindow(_store, bar).Show();
}
