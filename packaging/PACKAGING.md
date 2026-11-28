# Microsoft Store packaging

This folder holds everything needed to rebuild the Microsoft Store packages, so the Store app never depends on one PC.

- **Manifests — one per architecture** (they differ only in `ProcessorArchitecture`; using the wrong one gets the upload rejected):
  - `AppxManifest.arm64.xml` → for the ARM64 package
  - `AppxManifest.x64.xml` → for the x64 package
  - Copy the one you need into the package layout as `AppxManifest.xml` at build time.
- **Assets**: `Assets/` contains the package images the manifest references (`StoreLogo.png`, `Square150x150Logo.png`, `Square44x44Logo.png`, `Wide310x150Logo.png`, `SplashScreen.png`) plus `logo-master-1024.png`, the source artwork. Copy them into the layout's `Assets/` folder at build time.
- **Identity** (must match Partner Center exactly, do not edit casually):
  - Name: `NihonJFT.BTCTickerJPY`
  - Publisher: `CN=CF4B7848-0CD6-4468-862C-AED74DDE50B2`
  - Publisher display name: `NihonJFT`
  - Store ID: `9NTM8F16ZR3G`
- **Version**: bump `Version` in **both** manifests for every Store submission (e.g. `1.1.0.0`) and keep it in step with `<Version>` in `app/BTCTicker.csproj` and the CHANGELOG.
- The manifest declares a startup task (`BTCTickerStartup`, enabled) so the Store version starts at sign-in, and the `runFullTrust` + `internetClient` capabilities.
- Packages are built with Microsoft's `makemsix` tool from a layout folder (manifest + Assets + the published exe and its runtime files) and are left **unsigned** — Microsoft signs the package during Store certification.
- Build one package per architecture: `BTCTickerJPY_<version>_arm64.msix` and `BTCTickerJPY_<version>_x64.msix`, then upload both in Partner Center.
- **Settings note**: the manifest does not disable file-system virtualization, so the Store version keeps its settings in its own private app folder and does not share `settings.txt` with the script / Install.bat app.
