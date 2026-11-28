# BTC Ticker JPY

A tiny always-on-top ticker for Windows that shows the live **bitFlyer BTC/JPY** spot price just above the taskbar, with a sound alert when the price falls to a level you set.

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-blue) ![Built with](https://img.shields.io/badge/built%20with-C%23%20%2F%20.NET%208-purple)

## What it does

- Shows the live BTC/JPY last traded price from the [bitFlyer public API](https://api.bitflyer.com/v1/ticker?product_code=BTC_JPY), refreshed every 15 seconds
- Price turns **green** when it ticks up and **red** when it ticks down
- Sits above the taskbar (bottom-right by default); drag it anywhere
- **Price alert**: right-click → *Set alert price...* — when BTC falls to your price, the window flashes an "AT YOUR ALERT PRICE" message and plays a sound 3 times. The alert price is saved between runs (the Install.bat app and the script share one settings file; the Microsoft Store version keeps its own — see *Settings*)
- **Japanese UI**: the whole interface in Japanese or English — right-click → *Display → Language* (Auto follows Windows)
- **Tray icon** with the live price as its tooltip; double-click to hide/show the ticker, and it pops a notification when your alert fires
- **Display options**: Dark/Light theme, Compact/Large size, opacity, and an always-on-top switch — right-click → *Display*
- No account, no API key, no data collection — one read-only HTTPS request every 15 seconds. See the [privacy policy](https://sites.google.com/view/btcticker-privacy)

## Two versions

| Version | Folder | Needs |
|---|---|---|
| **Native app** (recommended) | `app/` | Windows 10/11 (ARM64 or x64) |
| **PowerShell script** | `script/` | Windows PowerShell 5.1+ |

### Native app

Build it yourself (requires the .NET 8 SDK):

```powershell
cd app
dotnet publish -c Release -r win-arm64 --self-contained true   # or win-x64
```

Or install from the **Microsoft Store** — search for **BTC Ticker JPY** (free). The Store version is Microsoft-signed and starts automatically when you sign in.

To install a self-built copy, use `Install.bat` (copies the app to `%LOCALAPPDATA%\BTCTicker` and creates Start Menu + Startup shortcuts) and `Uninstall.bat` to remove it.

> Note: an unsigned self-built exe may be blocked by Windows Smart App Control. The Microsoft Store version is signed and is not blocked.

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

Run the unit tests for the alert rules (any OS, .NET 8 SDK):

```
dotnet test tests/BTCTicker.Tests/BTCTicker.Tests.csproj
```

## License

MIT — see `LICENSE`.

---

Made by [NihonJFT](https://www.youtube.com/@NihonJFT).
