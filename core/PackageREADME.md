# BTCTicker.Core

The shared core library of [BTC Ticker JPY](https://github.com/arctichunterjp-ui/BTC-Ticker-JPY) — the free, open-source bitFlyer BTC/JPY desktop ticker for Windows and Linux.

It contains the parts of the app that have no UI dependencies, so both apps (WinForms on Windows, Avalonia on Linux) and the unit tests use exactly the same code:

- **`AlertState`** — the price-alert rules: fires when the price falls to your alert level, then re-arms only after the price recovers 0.5% above it (no repeated beeping when the price hovers at the level).
- **`UiStrings`** — every UI string in English and Japanese, with language resolution (Auto follows the OS).
- **`UiSettings`** — display preferences (language, theme, size, opacity, always-on-top) persisted as a small key=value file.
- **`Log`** — a tiny error logger with size-based rotation that never throws.

## Install

This package is published to **GitHub Packages**. GitHub's NuGet feed requires authentication even for public packages, so add the feed with a GitHub personal access token (read-only is fine):

```xml
<!-- nuget.config -->
<configuration>
  <packageSources>
    <add key="github" value="https://nuget.pkg.github.com/arctichunterjp-ui/index.json" />
  </packageSources>
</configuration>
```

```bash
dotnet add package BTCTicker.Core --version 1.2.0
```

## License

MIT — see the repository's `LICENSE`.
