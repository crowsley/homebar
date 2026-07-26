# Home Bar Testing Checklist

Use this checklist for releases and for pull requests that affect the relevant
area. Record the Windows build, monitor layout, display scaling, installation
type, and Home Bar version with the results.

## Build and package

- [ ] `dotnet build HomeBar.sln -c Release` completes with no errors.
- [ ] The self-contained `win-x64` publish completes.
- [ ] The installer completes and registers Home Bar in Windows installed apps.
- [ ] A machine with the local development certificate automatically signs the installed executable.
- [ ] Home Bar opens from the Start menu.
- [ ] The portable executable opens without installation.
- [ ] Uninstall removes application files without deleting user settings unexpectedly.

## Startup smoke test

- [ ] Home Bar stays running for at least 30 seconds.
- [ ] The bar is visible and responsive.
- [ ] Settings opens and reports the expected version.
- [ ] No new Home Bar application error appears in Windows Event Viewer.
- [ ] Closing and reopening Home Bar preserves settings and items.

## Items and shortcut library

- [ ] Files, folders, applications, `.lnk`, and `.url` shortcuts can be added.
- [ ] Dragging an item displays an insertion marker and reorders it correctly.
- [ ] Items can move between independent bars.
- [ ] Removing an item does not delete its original target.
- [ ] Imported `.lnk` and `.url` files appear in `%LOCALAPPDATA%\HomeBar\Shortcuts`.
- [ ] Deleting the original Desktop shortcut does not break the Home Bar item.
- [ ] Folder flyouts open, launch an item, and keep auto-hide from closing too early.

## Layout and displays

- [ ] Top, bottom, left, and right edges reserve the correct screen area.
- [ ] Mouse dragging snaps the bar to the intended edge.
- [ ] Horizontal and vertical item layouts switch correctly.
- [ ] Each bar remembers its monitor and edge after restart.
- [ ] Disconnecting and reconnecting a monitor recovers to an accessible display.
- [ ] Test at 100%, 125%, 150%, and 200% scaling where available.

## Appearance

- [ ] Light, dark, and system themes apply to the complete bar and all menu levels.
- [ ] Opaque, transparent, and glass modes visibly differ and persist after restart.
- [ ] Changing transparent or glass opacity does not fade or recolour pinned icons.
- [ ] Background, menu, and text colour pickers update all applicable surfaces.
- [ ] Labels, tooltips, icon size, spacing, alignment, and reverse order work.
- [ ] High-contrast mode keeps text and controls readable.

## Auto-hide and screen protection

- [ ] Auto-hide reveals from the configured strip and uses the configured delay.
- [ ] Menus and folder flyouts prevent premature hiding.
- [ ] Reduced-motion mode disables or reduces animation.
- [ ] Dimming starts after the configured inactivity period.
- [ ] **Keep original icon colours** leaves pinned icons at full colour while the bar dims.
- [ ] Pixel shifting stays within the configured range.
- [ ] Mouse or keyboard activity restores normal brightness and position.

## Keyboard and accessibility

- [ ] `Ctrl+Alt+Space` opens the search launcher.
- [ ] `Ctrl+F` opens search while the bar is focused.
- [ ] `Alt+1` through `Alt+9` launch the expected items.
- [ ] All menus and settings can be operated with the keyboard.
- [ ] Screen readers announce meaningful names for controls and pinned items.
- [ ] Touch mode provides larger usable targets.

## AI launcher

- [ ] Each listed provider opens in the default browser.
- [ ] ChatGPT and Perplexity receive the prompt through their supported web links.
- [ ] Copilot, Gemini, and Claude open their chat page and explain that the copied prompt must be pasted.
- [ ] **Use clipboard** imports text only when selected.
- [ ] The prompt is copied as a fallback when **Open in AI** is selected.
- [ ] Prompt prefixes are added once and persist correctly.
- [ ] A custom provider replaces `{query}` with an encoded prompt.
- [ ] Empty prompts and missing custom URLs display useful errors.

## Settings, recovery, and updates

- [ ] Apply, cancel, reset-page, and restore-default actions behave correctly.
- [ ] Exported settings can be imported into a fresh configuration.
- [ ] Corrupted primary settings recover from the automatic backup.
- [ ] Diagnostics export excludes or redacts sensitive pinned paths.
- [ ] Reset positions makes an inaccessible bar visible again.
- [ ] **Check for updates** correctly reports when the current version is latest.
- [ ] A newer test release downloads, verifies, installs, and restarts Home Bar.

## Report results

For a failure, open the
[bug-report form](https://github.com/crowsley/homebar/issues/new/choose) and
include concise reproduction steps, screenshots, and a reviewed diagnostic
archive when useful.
