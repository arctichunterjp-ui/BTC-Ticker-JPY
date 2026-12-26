# BTC Ticker JPY

<p align="center"><img src="packaging/Assets/logo-master-1024.png" width="120" alt="BTC Ticker JPY logo"></p>

A tiny ticker for Windows, Android and Linux that shows the live **bitFlyer BTC/JPY** spot price just above the taskbar, with a sound alert when the price falls to a level you set.

![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20Android%20%7C%20Linux-blue) ![Built with](https://img.shields.io/badge/built%20with-C%23%20%2F%20.NET%208-purple) [![Build](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY/actions/workflows/build.yml/badge.svg)](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY/actions/workflows/build.yml)

**Website: [arctichunterjp-ui.github.io/BTC-Ticker-JPY](https://arctichunterjp-ui.github.io/BTC-Ticker-JPY/)**

日本語: [README.ja.md](README.ja.md)

## Download

### ➡ Windows: [Get it from the Microsoft Store](https://apps.microsoft.com/detail/9NTM8F16ZR3G) (free) — the recommended install
### ➡ Android: [Get it on Google Play](https://play.google.com/apps/testing/com.nihonjft.btctickerjpy) — closed testing (join the [tester group](https://groups.google.com/g/btc-ticker-jpy-testers) first, then Become a tester)
### ➡ Linux: [Download the latest version](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY/releases/latest)

| Your computer | Download | Then |
|---|---|---|
| **Windows 10/11** (Intel or Snapdragon) | **Microsoft Store** — [BTC Ticker JPY](https://apps.microsoft.com/detail/9NTM8F16ZR3G) | Click **Get** — it installs signed by Microsoft and starts automatically when you sign in |
| **Android** | **Google Play** — [BTC Ticker JPY closed test](https://play.google.com/apps/testing/com.nihonjft.btctickerjpy) | Join [tester group](https://groups.google.com/g/btc-ticker-jpy-testers), then Become a tester and install |
| **Linux x64** (most PCs) | `BTCTicker-vX.Y.Z-linux-x64.tar.gz` | Extract, run `./run.sh` |
| **Linux ARM64** | `BTCTicker-vX.Y.Z-linux-arm64.tar.gz` | Extract, run `./run.sh` |

No .NET install needed — everything is included in each package.

> **Windows note:** the Store version is Microsoft-signed and never blocked — it's the one to use. A zip build is also on the [Releases page](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY/releases) for advanced users, but it is unsigned, so Windows Smart App Control may block it.

## What it does

- Shows the live BTC/JPY last traded price from the [bitFlyer public API](https://api.bitflyer.com/v1/ticker?product_code=BTC_JPY), refreshed every 15 seconds
- Price turns **green** when it ticks up and **red** when it ticks down
- Sits above the taskbar (bottom-right by default); drag it anywhere
- **Price alert**: right-click → *Set alert price...* — when BTC falls to your price, the window flashes an "AT YOUR ALERT PRICE" message and plays a chime. The alert price is saved between runs (the Install.bat app and the script share one settings file; the Microsoft Store version keeps its own — see *Settings*)
- **Optional sounds**: right-click → *Sounds* — a soft rising/falling chime on real price moves (0.10% or more; off by default) and a brighter chime when your target price is reached (on by default). Switch either on or off any time
- **Japanese UI**: the whole interface in Japanese or English — right-click → *Display → Language* (Auto follows Windows)
- **Tray icon** with the live price as its tooltip; double-click to hide/show the ticker, and it pops a notification when your alert fires
- **Display options**: Dark/Light theme, Compact/Large size, opacity, and an always-on-top switch — right-click → *Display*
- **Bit the mascot**: a small coin character in the window and the tray icon that reacts to the price (happy up, worried down, sleepy when quiet, panics at your alert). Turn it off in right-click → *Display → Mascot (Bit)*
- No account, no API key, no data collection — one read-only HTTPS request every 15 seconds. See the [privacy policy](https://sites.google.com/view/btcticker-privacy)

## Screenshots

The ticker above the taskbar:

![BTC Ticker JPY on the desktop](docs/screenshot-desktop.jpg)

When the price reaches your alert level:

![BTC Ticker JPY in its alert state](docs/screenshot-alert.jpg)

Android version: live price, USD chart with JPY price, price alert with beep + vibration, and the upper-touch signal card.

![BTC Ticker JPY on Android](docs/screenshot-android-main.png)

![BTC Ticker JPY Android signal](docs/screenshot-android-signal.png)

The Linux version, running live (Japanese UI, alert state):

![BTC Ticker JPY for Linux - Japanese alert state](docs/screenshot-linux-ja-alert.jpg)

The Linux version in English, light theme, large size:

![BTC Ticker JPY for Linux - English light theme](docs/screenshot-linux-en-light.jpg)

## Versions

| Version | Folder | Needs |
|---|---|---|
| **Windows app** (recommended on Windows) | `app/` | Windows 10/11 (ARM64 or x64) |
| **Android app** | `android/` | Android (Google Play closed testing) |
| **Linux app** | `linux/` | Any modern Linux desktop (x64 or ARM64) |
| **PowerShell script** | `script/` | Windows PowerShell 5.1+ |

The Windows and Linux apps share the same alert rules, settings files, UI strings and logger — only the window layer differs (WinForms on Windows, Avalonia on Linux).

### Native app

The easy way is the Microsoft Store — see **Download** above. It's Microsoft-signed and starts automatically when you sign in. (The Releases zip + Install.bat still works too.)

Or build it yourself (requires the .NET 8 SDK):

```powershell
cd app
dotnet publish -c Release -r win-arm64 --self-contained true   # or win-x64
```

To install a self-built copy, use `Install.bat` (copies the app to `%LOCALAPPDATA%\BTCTicker` and creates Start Menu + Startup shortcuts) and `Uninstall.bat` to remove it.

### Android app

Google Play closed testing — see **Download** above. Source in `android/` (native Kotlin, Gradle). Signing keystore/passwords are private and not in this repo.

### Linux app

The easy way is the ready-made tarball — see **Download** above. Or build it yourself (requires the .NET 8 SDK):

```bash
cd linux
dotnet publish -c Release -r linux-x64 --self-contained true   # or linux-arm64
```

Settings live in `~/.local/share/BTCTicker` (`settings.txt`, `ui.txt`, `error.log`). The alert sound plays through `paplay`/`aplay` when present. Tray-icon support depends on your desktop environment.

### PowerShell script

```powershell
cd script
.\Start-BTC-Ticker.bat
```

Right-click the ticker to set the alert price or exit.

## Settings

The alert price is stored in `%LOCALAPPDATA%\BTCTicker\settings.txt`, shared by the script and the Install.bat app. Default: ¥9,200,000.

The Microsoft Store (MSIX) version stores its settings in its own private app folder instead — Windows redirects Store apps' local data — so the Store version does **not** share the alert price with the script. Set the price once inside whichever version you use.

Display preferences (language, theme, size, opacity, always-on-top) live in `ui.txt` in the same folder. If something goes wrong, `error.log` in that folder records it — right-click → *Open log folder*.

## Troubleshooting

If the ticker stops updating or misbehaves, right-click → *Open log folder* and look at `error.log`. Include it when reporting a problem.

## Development

The shared logic (alert rules, UI strings, settings, logger) lives in the **BTCTicker.Core** library in `core/`, used by both apps and published as a NuGet package on [GitHub Packages](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY/pkgs/nuget/BTCTicker.Core) — see `core/PackageREADME.md` for how to consume it.

Run the unit tests for the alert rules (any OS, .NET 8 SDK):

```
dotnet test tests/BTCTicker.Tests/BTCTicker.Tests.csproj
```

## License

MIT — see `LICENSE`.

---

Made by [NihonJFT](https://www.youtube.com/@NihonJFT).
