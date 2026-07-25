# Home Bar v1.0 Phase Completion

This document is the release gate for Home Bar v1.0. A public `v1.0.0` tag must
not be created until every required phase is complete and the release validation
section passes.

## Phase 1 — Release foundation

- [x] Public `crowsley/homebar` repository
- [x] Automated Windows build workflow
- [x] Unsigned Inno Setup installer
- [x] Portable ZIP packaging
- [x] GitHub Releases update feed
- [x] Application-side update notifications

## Phase 2 — Bars, monitors, and editing

- [x] Multiple independent named bars
- [x] Per-bar monitor, edge, appearance, and items
- [x] Existing-settings migration
- [x] Monitor-aware edge docking
- [x] Drag-to-reorder with insertion marker
- [x] Drag items and separators between bars
- [x] Folder flyout menus
- [x] Multi-bar export and import

## Phase 3 — Startup, auto-hide, and display protection

- [x] Configurable startup delay
- [x] Optional restart after an unexpected failure
- [x] Configurable reveal-strip thickness
- [x] Auto-hide animation and reduced-motion behavior
- [x] Keep visible while menus and flyouts are active
- [x] Adaptive inactivity dimming
- [x] Pixel shifting
- [x] Option to hide static bar elements while dimmed

## Phase 4 — Icons, keyboard, and accessibility

- [x] Native shell icon extraction
- [x] In-memory icon cache
- [x] Shortcut, folder, URL, and packaged-app icon handling
- [x] Global show/search shortcut
- [x] Number-key item launching
- [x] Search-to-launch window
- [x] Screen-reader names and keyboard operation
- [x] High-contrast support
- [x] Touch-size and reduced-motion options

## Phase 5 — Safety, diagnostics, and recovery

- [x] Settings schema validation
- [x] Atomic settings replacement
- [x] Automatic previous-settings backup
- [x] Backup recovery after corruption
- [x] Diagnostic event log
- [x] Restart command
- [x] Reset inaccessible bar positions
- [x] Diagnostic export
- [x] Full reset and settings-folder access

## Phase 6 — Release validation

- [x] Release build succeeds with zero warnings and errors
- [x] Automated workflow succeeds
- [x] Installer performs a clean installation
- [x] Start-menu entry launches Home Bar
- [x] Upgrade preserves settings
- [x] Uninstaller removes application files and shortcuts
- [x] Portable build launches
- [x] Update checker recognizes the published release
- [x] `v1.0.0` GitHub release is public and downloadable

## Signing

v1.0 uses an unsigned installer. Windows may display an “Unknown publisher”
warning. The workflow keeps a clear signing insertion point for a future trusted
code-signing certificate.
