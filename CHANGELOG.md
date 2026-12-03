# Changelog

All notable changes to BTC Ticker JPY. Versions match the Microsoft Store package version (major.minor).

## [Unreleased]

### Changed
- **Windows download moved to the Microsoft Store**: v1.0 went live in the Store on Nov 30, 2026, so the README, the website and the GitHub profile now point Windows users to the Store listing (the Releases zip remains available as an unsigned alternative).
- The shared code (alert rules, UI strings, settings, logger) moved from `app/` into its own **BTCTicker.Core** library project (`core/`). The Windows app, Linux app and tests now reference it as a project instead of compiling linked copies. No behaviour changes.

### Added
- **BTCTicker.Core NuGet package** published to GitHub Packages with each release, so the alert/settings code can be reused by other projects.

## [1.2.1] - 2026-12-03

Store certification fix. 1.2.0 failed Microsoft Store certification ("the product crashes at launch", policy 10.1.2.10); the certification crash log showed an unhandled .NET exception at launch without naming it. This release hardens the whole startup path so a launch problem can never kill the app silently again:

### Fixed
- **Startup can no longer crash the app**: the whole startup is wrapped in a last-resort handler that logs the exact exception to `error.log` and shows it, instead of the process dying.
- **Tray icon is guarded**: if the Windows notification area is not ready when the app starts (fresh sign-in, auto-start at logon), the app keeps running without the icon and retries after the first successful price update.
- **Window position restore is guarded**: a missing primary screen or DPI error falls back to a safe default position.
- **Font setup is guarded**: a font problem leaves the labels on their current font instead of stopping startup.

### Added
- A "Starting BTC Ticker JPY vX.Y.Z" line is written to `error.log` on every launch, so any future launch problem leaves its exact cause in the log.

## [1.2.0] - 2026-11-28

Note: 1.1.0 was tagged on GitHub but never submitted to the Store, so this is the first Store update — it ships the 1.1.0 fixes together with everything below.

### Added
- **Linux version** (`linux/`): the same app built with Avalonia, sharing the alert rules, settings, strings and logger with the Windows app. Live price, tray icon, themes, sizes and Japanese UI included; packages for linux-x64 and linux-arm64 are attached to each release.
- **Japanese UI**: every label, menu, dialog and message in Japanese (Yu Gothic UI font). Right-click → *Display → Language*: Auto (follows Windows), English or 日本語.
- **Tray icon**: the coin icon lives in the system tray with the live price as its tooltip. Double-click it (or right-click → *Show / hide ticker*) to hide or bring back the window, and when your alert fires it also pops a notification.
- **Display options** (right-click → *Display*): Dark/Light theme, Compact/Large window size, opacity (100/90/75/50%), and an Always-on-top switch. Preferences are saved in `ui.txt` next to the other settings.
- **Error log**: failures (network errors, settings read/write problems, crashes) are written to `error.log` in the settings folder, capped at ~256 KB. Network outages log one line when they start and one when the connection comes back. Right-click → *Open log folder* to find it.
- **Unit tests** for the alert rules, UI settings and language strings (`tests/BTCTicker.Tests`), run by GitHub Actions before every build.
- The app now has a proper icon (the Bitcoin-orange coin) instead of the default one.

### Changed
- **Modern look**: Windows 11 rounded corners and a subtle border in both themes.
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
