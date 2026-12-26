# Changelog

All notable changes to BTC Ticker JPY. Versions match the Microsoft Store package version (major.minor).

## [Android 1.0.1] - 2026-12-25

### Added
- **Android app** (native Kotlin, `android/`): live bitFlyer BTC/JPY price, USD chart with JPY price, price alert with beep + vibration, upper-touch signal card. Published to Google Play closed testing Dec 25, 2026; source added to this repo Dec 26, 2026 (no keystore/passwords).

## [1.5.0] - 2026-12-15

### Added
- **BUY / SELL-HOLD-CASH / HOLD signal** (Shah's coin-accumulation rule): a badge line under the price plus a right-click *Signal* submenu with the reason, zones and attempt count. If the upper liquidity zone is touched again and again but no hourly candle ever closes above the shelf above it, the signal watches the lower pool; when the defense and lower pool break on an hourly close it reads **SELL / HOLD CASH** ("Upper zone attempted Nx, never closed above - bottom breakout, hold cash to increase coins"). A close above the shelf cancels the downside bias. **BUY** fires when the price reaches your rebuy (alert) level set below the defense, or after a lower sweep that closes back above the defense. bitFlyer's public API has no candle endpoint, so the app builds its own hourly candles from its price polls and keeps a week of them locally (`signal-candles.txt`); only closed hours are judged, so a fresh install shows "Gathering hourly candles" at first. Zones are automatic by default, or name them in advance in `ui.txt` (`signalupper`, `signalshelf`, `signaldefense`, `signallower`) for the precise form of the rule. Toggle in right-click → *Signal* → *Show signal*. English/Japanese. The signal is price-only and is not financial advice - you decide. Verified with unit tests including a Dec 12-15, 2026 backtest fixture (upper ¥7.70M attempted 3x, peak ¥7,851,796, no close above ¥7,875,000, ¥7.42M break flips SELL only at the break).

## [1.4.3] - 2026-12-15

### Changed
- **The line under the price now always shows how far your alert is from the current price.** If the alert is set above the price (a target), it reads e.g. "bitFlyer spot - alert ¥9,030,180 is 22.3% above" instead of "AT YOUR ALERT PRICE - check bitFlyer", which was wrong whenever the alert sat above the market. Below the price it reads "…is X% below" as before, and exactly at the alert "at your alert price ¥… (0.0%)". The percent is relative to the current price in both directions, rounded to one decimal. Alert firing, sounds, notification and Bit's mood are unchanged. Japanese text updated to match. Requested by Shah.
- **"Set alert price" dialog redesigned** (Shah's mock-up): themed to match the ticker (dark/light), shows the current price, −/+ buttons (click, hold to repeat, arrow keys, mouse wheel), a step selector (¥1,000 / ¥10,000 / ¥100,000), quick-set buttons (−5% / −10% / −20% / Current), and a live line showing how far the entered price is from the current price ("21.2% below the current price."). Enter sets the alert, Esc cancels; full-width Japanese digits still parse. Same dialog on Linux. The CI smoke test now clicks through the dialog in both themes and languages.

## [1.4.2] - 2026-12-13

### Fixed
- **"Set alert price..." still failed with "Parameter is not valid" in 1.4.0 — real root cause found.** `ApplyFonts` disposed the labels' *previous* fonts, and on the first call that previous font is the inherited, process-wide `Control.DefaultFont`. Disposing that shared font broke every control created afterwards that reads its font height (`NumericUpDown` in 1.2.2/1.3.0, the replacement `TextBox` in 1.4.0 — which is why swapping the control did not cure it). Only the fonts the app created itself are disposed now. This is also the most likely real cause behind the 1.2.0/1.2.1 launch crashes on the certification machines. Diagnosis and fix contributed by Shah.
- **CI smoke test strengthened**: `--selftest-dialog` now constructs the main form first (running `ApplyFonts`, like a real launch) and checks the shared default font is still alive before building the dialog. The old self-test built the dialog in isolation, which is exactly why it missed this bug.
- **Japanese full-width digits are accepted in "Set alert price"**: `９２０００００`, full-width commas and the yen sign no longer show "invalid price". The parser moved into the shared core (`PriceParser`, unit-tested) and the Linux dialog uses it too; on Linux an invalid price now keeps the dialog open with a message instead of closing like Cancel.
- **Moving the ticker between monitors with different display scaling** now re-applies the layout, fonts and menu spacing (`OnDpiChanged`), so text and window stay in step. (Fonts stay point-sized: pixel-unit fonts throw in `Font.SizeInPoints` on machines without a full interactive desktop — CI and Store certification — as the smoke test proved.)
- **Menu font handle leak**: the right-click menu created a new font for the menu and every submenu on each setting change and never released them. One shared font per menu build now, disposed one generation later.
- **`Install.bat` could not update a running ticker** (Windows will not overwrite a running .exe, and the failure went unnoticed). It now stops the running copy first and stops with an error if the copy fails.

### Changed
- **CI**: GitHub Releases, the NuGet package and the Linux tarballs are now published only after the unit tests and the launch smoke test pass. The smoke test also fails on guarded font / icon / mascot errors in `error.log`, not only on fatal startup errors.

*(1.4.1 was built with the root-cause dialog fix but never released; 1.4.2 supersedes it and ships everything together.)*

## [1.4.0] - 2026-12-12

### Added
- **Optional price sounds** (right-click → *Sounds*): a soft rising chime when the price moves up and a soft falling tone when it moves down — only on a real move of 0.10% or more, never on every poll — plus a brighter three-note chime when the price reaches your alert (target) price, crossing in either direction, re-arming after the price moves 0.5% away. The target chime is on by default (it replaces the old Windows exclamation beeps); price up/down sounds are off by default. Both are simple on/off switches, remembered between runs, and switching one on plays a preview. The sounds are small original tones composed for this app.
- **CI dialog smoke test**: the launch smoke test now also constructs the real alert-price dialog and the styled menu (`--selftest-dialog`, including the Sounds submenu and loading the embedded sound files) on the clean Windows runner, so a control-constructor crash like the one below fails the build instead of reaching users.

### Fixed
- **"Set alert price..." crashed before the dialog could open** (the 1.3.0 error box reported "Parameter is not valid"). The number spinner control (`NumericUpDown`) measures the font height inside its constructor, and that measurement throws `ArgumentException` on some machines — Shah's Surface included, where error.log shows the identical stack on every click since 1.2.2. The price box is now a plain text field: type the yen price (commas optional), OK validates it and keeps the dialog open with a gentle message if the input is not a number. The dialog's custom font assignment (the only one in the app) was also removed, returning to the proven default font.

### Changed
- **Right-click menu restyled to match the ticker** (and Windows 11): charcoal background, light text, Bitcoin-orange hover accent and tick, roomier item padding — following the dark/light theme setting. Same items, same behaviour; if styling ever fails the classic menu is used instead.

*(1.3.1 was built with the dialog fix and menu restyle but never released; 1.4.0 supersedes it and ships everything together.)*

## [1.3.0] - 2026-12-11

### Fixed
- **"Set alert price..." appeared to do nothing** on high-DPI displays. The dialog now uses the same manual `DeviceDpi` scaling as the main window (it previously rendered at fixed 96-DPI pixel sizes, tiny at 150%/200% scaling), forces itself to the front with the caret in the price box when opened (its owner is a no-focus tool window, often invoked from the tray menu, so it could open unseen), and reports any failure in a message box instead of failing silently.
- **Changing the display size moved the ticker and it never came back.** Resizing (Compact <-> Large, mascot on/off) now keeps the bottom-right corner planted instead of growing from the top-left corner and being pushed inward by the screen clamp.

### Changed
- **Windows download moved to the Microsoft Store**: v1.0 went live in the Store on Nov 30, 2026, so the README, the website and the GitHub profile now point Windows users to the Store listing (the Releases zip remains available as an unsigned alternative).
- The shared code (alert rules, UI strings, settings, logger) moved from `app/` into its own **BTCTicker.Core** library project (`core/`). The Windows app, Linux app and tests now reference it as a project instead of compiling linked copies. No behaviour changes.

### Added
- **Bit, the mascot**: a small gold coin character that lives in the ticker window and as the tray icon, and reacts to the price - happy when it ticks up, worried when it ticks down, sleepy when it is quiet or offline, wide-eyed when the price is within 3% of your alert, and panicking when the alert fires. It hops or shakes only while visible and only if Windows animations are on. Switch it off any time: right-click -> *Display -> Mascot (Bit)* (the tray then shows the classic coin icon again). The mood rules live in the shared core (`Mood.cs`, unit-tested) and build on the existing alert rules.
- **BTCTicker.Core NuGet package** published to GitHub Packages with each release, so the alert/settings code can be reused by other projects.

## [1.2.2] - 2026-12-09

Store certification fix, second round. 1.2.1 also failed certification (policy 10.1.2.10, "crashes at launch", review completed Dec 7, 2026) — but this time the 1.2.1 error dialog was captured in the tester's screenshot, and it names the failure: an `ArgumentException: Parameter is not valid` while the main window was being created. The new CI launch smoke test then reproduced the crash on a clean Windows machine and captured the full stack trace, which pins the root cause exactly: WinForms **auto-scaling** (`AutoScaleMode.Dpi`, added in 1.1.0 — v1.0 did not have it) converts the default font to a Win32 logfont during `ResumeLayout` (`Font.ToHfont` → `Font.ToLogFont`), and that conversion throws when the app runs without a full interactive desktop session, as on the certification machines. On a normal desktop it succeeds, which is why the app always worked on the developer's own Surface.

### Fixed
- **WinForms auto-scaling removed** from the main window and the alert-price dialog. Layout is now scaled manually by the monitor's `DeviceDpi` (a plain integer that is always safe to read), re-applied in `OnLoad` once the window handle exists. Same 125%/150%/200% behaviour, no logfont conversion anywhere in startup.
- **App icon converted to the classic BMP/DIB `.ico` format** (all 8 sizes) and the icon assignments are individually guarded, removing the other GDI+ suspect from the startup path.
- **Error log now records the full exception** (type, message, stack trace, inner exceptions) instead of only the type and message — and the fatal-startup dialog shows the stack trace too, so a failure on any machine is self-diagnosing.

### Added
- **CI launch smoke test**: every build now also launches the published app on a clean Windows runner and fails if it exits early or logs a fatal startup error.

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
