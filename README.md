# Home Bar

Home Bar is a modern desktop shortcut bar for Windows 11. It is inspired by
[Linkbar](https://github.com/ATGH15102AFMLD/Linkbar), but uses a new .NET 8/WPF
codebase designed for current Windows displays and desktop behavior.

## Home Bar 1.0.8

Home Bar 1.0.8 is the current public release. On a development machine that
already has the `Home Bar Local Development` certificate, the installer
automatically signs each newly installed test build before launching it.

### Download

- [Download the Windows installer](https://github.com/crowsley/homebar/releases/download/v1.0.8/HomeBar-Setup-1.0.8.exe)
- [Download the portable ZIP](https://github.com/crowsley/homebar/releases/download/v1.0.8/HomeBar-1.0.8-portable.zip)
- [View the release notes](https://github.com/crowsley/homebar/releases/tag/v1.0.8)

The installer is currently unsigned, so Windows may show a security warning.
The release downloads include SHA-256 digests published by GitHub.

Developers preparing a release and users checking a download should follow the
[Windows signing and safety guide](SIGNING.md).

### Main features

- Native desktop app bar that reserves screen space
- Top, bottom, left, or right screen-edge positioning
- Multiple independent bars and full multi-monitor selection
- Mouse-drag repositioning with snap-to-edge docking
- Automatic horizontal or vertical layout based on the screen edge
- Windows 11 dark, light, and system themes
- Opaque, transparent, and glass modes with saved opacity
- Colour pickers for the bar background, menus, and text
- Configurable icon size, spacing, labels, tooltips, alignment, and ordering
- Drag-and-drop pinning, reordering, insertion markers, and cross-bar movement
- Folder flyout menus that cooperate with auto-hide
- Private storage for imported `.lnk` and `.url` shortcuts
- Cached native Windows icons for files, folders, and shortcuts
- Start-with-Windows, delayed startup, and crash recovery controls
- Animated auto-hide, configurable reveal strip, and reduced-motion support
- OLED/LED protection with dimming, pixel shifting, and static-element hiding
- Global `Ctrl+Alt+Space` search and `Alt+1` through `Alt+9` launching
- Screen-reader labels, high contrast, touch sizing, and keyboard navigation
- AI launcher for ChatGPT, Copilot, Gemini, Claude, Perplexity, or a custom provider
- Settings export/import, automatic backups, diagnostics, and position recovery
- One-click GitHub updates with published SHA-256 digest verification
- Unsigned Windows installer, uninstall support, and portable package

### Recent changes

#### 1.0.8

- Pinned-item tooltips now show only the shortcut or icon display name.
- Internal shortcut storage paths are no longer shown when hovering over icons.
- Application, installer, and Settings version information was updated to 1.0.8.

#### 1.0.7

- Application, installer, and Settings version information was synchronized at
  1.0.7 so automatic update checks and release downloads identify the build
  correctly.

## Install

Download and run `HomeBar-Setup-1.0.8.exe`. The installer registers Home Bar in
the Start menu and Windows installed-apps list and provides normal uninstall
support.

For a no-install version, extract the portable ZIP and run `HomeBar.exe`.

## Use

Run Home Bar, then drag applications, shortcuts, files, or folders onto the bar.
Use the three-dot menu or drag handle to move it to the top, bottom, left, or
right edge of any connected monitor.

Settings are stored in:

```text
%LOCALAPPDATA%\HomeBar\settings.json
```

### Keeping the desktop uncluttered

When a `.lnk` or `.url` shortcut is added, Home Bar copies it into:

```text
%LOCALAPPDATA%\HomeBar\Shortcuts
```

The original Desktop shortcut can then be deleted without breaking its Home Bar
item. Select **Menu → Backup and recovery → Open shortcut library** to open the
managed folder. Shortcuts created with older releases should be removed and
added again once so Home Bar can import them.

### Automatic updates

Select **Menu → Check for updates**. When a newer GitHub release is available,
Home Bar can download the installer, verify its published SHA-256 digest when
available, close, install the update, and restart automatically.

Version 1.0.1 or later can install this update from **Check for updates**.

### AI launcher

The AI launcher opens ChatGPT, Microsoft Copilot, Google Gemini, Claude,
Perplexity, or a configured custom provider in the default browser. ChatGPT,
Perplexity, and custom providers using `{query}` can receive the prompt in the
link. Copilot, Gemini, Claude, and custom providers without `{query}` open the
correct chat page with the prompt copied; press `Ctrl+V`, then send. Home Bar
does not host an AI model or require an API key.

## Build from source

Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0), then:

```powershell
dotnet build HomeBar.sln
dotnet publish src/HomeBar/HomeBar.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The published application will be under:

```text
src/HomeBar/bin/Release/net8.0-windows10.0.19041.0/win-x64/publish/
```

The GitHub release workflow builds the installer and portable ZIP when a
version tag such as `v1.0.8` is pushed.

## Community and testing

- Read [CONTRIBUTING.md](CONTRIBUTING.md) before proposing a change.
- Follow the [public testing checklist](docs/TESTING.md) when testing a build.
- Use the [issue form](https://github.com/crowsley/homebar/issues/new/choose) to report a bug or request a feature.
- Report vulnerabilities privately according to [SECURITY.md](SECURITY.md).
- Follow [SIGNING.md](SIGNING.md) for release signing and download verification.
- Participation is governed by the [Code of Conduct](CODE_OF_CONDUCT.md).

## Relationship to Linkbar

This repository is a clean implementation, not a source-code fork. Linkbar was
the product inspiration and is MIT licensed. Keeping the implementation separate
lets Home Bar move to supported Windows tooling without carrying forward Delphi
UI and compatibility constraints.

## License

MIT — see [LICENSE](LICENSE).
