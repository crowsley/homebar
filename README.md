# Home Bar

Home Bar is a modern desktop shortcut bar for Windows 11. It is inspired by
[Linkbar](https://github.com/ATGH15102AFMLD/Linkbar), but uses a new .NET 8/WPF
codebase designed for current Windows displays and desktop behavior.

## Home Bar 1.0

- Native top or bottom desktop app bar that reserves screen space
- Windows 11 dark backdrop and rounded interaction surfaces
- Per-monitor V2 high-DPI support
- Drag files, applications, shortcuts, or folders onto the bar to pin them
- Click to launch; right-click to remove
- Persistent per-user configuration
- Framework-dependent single-file x64 publishing
- Windows 11 menu with New, clear, lock, sort, settings, and close actions
- Settings pages for panel layout, items, auto-hide, additional options, and app information
- Configurable icon size, spacing, labels, tooltips, alignment, ordering, theme, and always-on-top
- Add files or folders through a picker and insert visual separators
- Opaque, transparent, and glass bar modes with saved opacity
- Custom background, menu, and text colours using hex colour values
- Optional OLED/LED protection that dims the complete bar after inactivity
- Branded application icon and one-click Desktop or Start-menu shortcut creation
- Mouse-drag repositioning with snap-to-edge docking on the top, bottom, left, or right
- Automatic horizontal or vertical item layout based on the docked edge
- AI Launcher for ChatGPT, Copilot, Gemini, Claude, Perplexity, or a custom provider
- Private shortcut library: imported `.lnk` and `.url` files are copied into Home Bar,
  so the original Desktop shortcut can be deleted without breaking the bar item
- One-click updates: Home Bar downloads the installer from the latest GitHub release,
  verifies its published SHA-256 digest when available, installs it, and restarts
- Optional reusable AI prompt prefix and explicit clipboard-to-AI workflow
- Start-with-Windows control plus settings export, import, reset, and recovery access
- Multiple named bars with independent monitor, edge, appearance, and items
- Cross-bar drag reordering with insertion markers
- Folder flyouts that cooperate with auto-hide
- Startup delay and optional crash recovery
- Animated auto-hide with configurable reveal strip and reduced-motion support
- Adaptive OLED protection with pixel shifting and static-element hiding
- Native cached Windows shell icons
- Global `Ctrl+Alt+Space` search, `Ctrl+F`, and `Alt+1` through `Alt+9` launching
- High-contrast, touch-size, screen-reader, and keyboard accessibility
- Atomic settings, automatic backup recovery, diagnostics, restart, and position repair
- Unsigned Windows installer, uninstall support, portable package, and GitHub update checks

## Build

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), then:

```powershell
dotnet build HomeBar.sln
dotnet publish src/HomeBar/HomeBar.csproj -c Release
```

The published application will be under:

```text
src/HomeBar/bin/Release/net8.0-windows10.0.19041.0/win-x64/publish/
```

## Use

Run `HomeBar.exe`, then drag apps, shortcuts, files, or folders onto the bar.
Use the three-dot menu to move it between the top and bottom of the desktop.
Settings are stored in `%LOCALAPPDATA%\HomeBar\settings.json`.

## Direction

The next milestones are multi-monitor selection, reorder by dragging, folder
flyouts, jump-list integration, startup registration, localization, ARM64
publishing, and an MSIX installer.

## Relationship to Linkbar

This repository is a clean implementation, not a source-code fork. Linkbar was
the product inspiration and is MIT licensed. Keeping the implementation separate
lets Home Bar move to supported Windows tooling without carrying forward Delphi
UI and compatibility constraints.

## License

MIT — see [LICENSE](LICENSE).
