# Changelog

All notable changes to BTC Ticker JPY. Versions match the Microsoft Store package version (major.minor).

## [Unreleased]

### Added
- **Error log**: failures (network errors, settings read/write problems, crashes) are written to `error.log` in the settings folder, capped at ~256 KB. Network outages log one line when they start and one when the connection comes back. Right-click → *Open log folder* to find it.
- **Unit tests** for the price-alert rules (`tests/BTCTicker.Tests`), run by GitHub Actions before every build.

### Changed
- The alert rules moved out of the window code into `app/AlertLogic.cs` so they can be tested. Behaviour is unchanged.

### Fixed
- PowerShell script: the alert sound no longer freezes the window for about 2 seconds.
- PowerShell script: dragging no longer jumps a few pixels when it starts, and the bottom line of text can be dragged too.

## [1.1.0] - 2026-11-28

### Packaging
- Separate Store manifests per architecture (`packaging/AppxManifest.arm64.xml`, `packaging/AppxManifest.x64.xml`) so the x64 package is no longer labelled ARM64, and the package logo assets are committed under `packaging/Assets/`.
- README no longer claims the Store version shares its alert price with the script — Store apps keep settings in a private folder.

### Fixed
- **Repeated alert beeping**: the alert now re-arms only after the price rises 0.5% above the alert price, so a price bouncing around the alert level no longer beeps on almost every refresh.
- **Clipped text at high display scaling**: the app is now per-monitor DPI-aware and scales its layout at 125%/150%/200% scaling.
- **Overlapping price requests**: a reentrancy guard stops the timer, startup and the settings dialog from running price updates at the same time.
- **Stale prices shown silently**: when the connection drops, the price now greys out and the status line shows how many minutes old it is.
- A hand-edited `settings.txt` can no longer crash the settings dialog (the saved alert price is clamped to the valid range).

### Added
- **Single-instance guard**: the Store auto-start and the Install.bat startup shortcut can no longer launch two stacked tickers.
- **Position memory**: the ticker reopens where you dragged it (validated against connected monitors), with a "Reset position" menu item.
- **About box** (right-click → About...): shows the version, "Not affiliated with bitFlyer — not financial advice", and a link to the privacy policy.
- New logo and Store screenshots (Bitcoin-orange coin design).

### Changed
- The app now identifies itself honestly to the bitFlyer API (`BTCTicker/1.1.0`) instead of using a browser user-agent string.
- The ticker no longer steals keyboard focus when it appears, and it stays out of Alt+Tab like a real taskbar widget.
- `Install.bat` now stops with a clear message if the app hasn't been built yet.

## [1.0.0] - 2026-11-27

- First release, submitted to the Microsoft Store.
- Live bitFlyer BTC/JPY price above the taskbar, refreshed every 15 seconds, green/red on up/down ticks.
- Sound alert at a user-set price (right-click → "Set alert price..."), saved between runs. The script and the Install.bat app share one settings file; the Store (MSIX) version keeps its own settings in its private app folder.
- Builds for Windows ARM64 and x64.
