# Microsoft Store packaging

`AppxManifest.xml` is the package manifest for the Microsoft Store build of BTC Ticker JPY. It controls the app's Store identity, version and auto-start behaviour — keep it in step with each release.

- **Identity** (must match Partner Center exactly, do not edit casually):
  - Name: `NihonJFT.BTCTickerJPY`
  - Publisher: `CN=CF4B7848-0CD6-4468-862C-AED74DDE50B2`
  - Publisher display name: `NihonJFT`
  - Store ID: `9NTM8F16ZR3G`
- **Version**: bump the manifest `Version` for every Store submission (e.g. `1.1.0.0`) and keep it in step with `<Version>` in `app/BTCTicker.csproj` and the CHANGELOG.
- The manifest declares a startup task (`BTCTickerStartup`, enabled) so the Store version starts at sign-in, and the `runFullTrust` + `internetClient` capabilities.
- **Assets** live in the package layout at build time (StoreLogo, Square150x150Logo, Square44x44Logo, Wide310x150Logo, SplashScreen). The current logo set is the Bitcoin-orange coin design.
- Packages are built with Microsoft's `makemsix` tool from a layout folder (manifest + Assets + the published exe and its runtime files) and are left **unsigned** — Microsoft signs the package during Store certification.
- Build one package per architecture: `BTCTickerJPY_<version>_arm64.msix` and `BTCTickerJPY_<version>_x64.msix`, then upload both in Partner Center.
