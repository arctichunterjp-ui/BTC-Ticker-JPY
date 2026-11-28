# Contributing to BTC Ticker JPY

Thanks for your interest. This is a small, single-purpose app — it shows the live bitFlyer BTC/JPY price and alerts you at a price you set — and contributions that keep it small, fast and dependency-light are the best fit.

## Ways to help

- **Report a bug** — use the bug report form. The `error.log` from the app's log folder (right-click → *Open log folder*) helps a lot.
- **Suggest a feature** — use the feature request form, or start a thread in [Discussions](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY/discussions).
- **Ask a question** — [Discussions](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY/discussions), not issues.
- **Send code** — pull requests are welcome; see below.

## Development

You need the .NET 8 SDK.

```powershell
# Windows app
cd app
dotnet publish -c Release -r win-arm64 --self-contained true   # or win-x64

# Linux app
cd linux
dotnet publish -c Release -r linux-x64 --self-contained true   # or linux-arm64

# Tests (alert rules — run on any OS)
dotnet test tests/BTCTicker.Tests/BTCTicker.Tests.csproj
```

The Windows and Linux apps share the **BTCTicker.Core** library (`core/` — `AlertLogic.cs`, `Strings.cs`, `UiSettings.cs`, `Log.cs`), which is also published as a NuGet package. If you change shared behaviour, change it there so both apps stay in step, and add or update the unit tests.

## Pull requests

- Keep changes focused — one thing per PR.
- Make sure `dotnet test` passes and both apps still build; CI checks this on every PR.
- Add user-facing changes to `CHANGELOG.md` under *Unreleased*.
- New UI text goes in `Strings.cs` in **both** English and Japanese.

## A note on scope

Features that need an account, an API key, or data collection do not fit this app's design (see the [privacy policy](https://sites.google.com/view/btcticker-privacy)) and are unlikely to be accepted.
