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
- Packages are built from a layout folder (manifest + Assets + the published exe and its runtime files) and are left **unsigned** — Microsoft signs the package during Store certification.
- Build one package per architecture: `BTCTickerJPY_<version>_arm64.msix` and `BTCTickerJPY_<version>_x64.msix`, then upload both in Partner Center.

## Building a package

For each architecture (`arm64` or `x64`):

1. Publish the app into a layout folder:
   `dotnet publish app/BTCTicker.csproj -c Release -r win-<arch> --self-contained true -o layout-<arch>`
2. Copy the matching manifest into the layout as `AppxManifest.xml` (the two manifests are identical except for `ProcessorArchitecture` — when you change one, change the other).
3. Copy `packaging/Assets/` into the layout as `layout-<arch>/Assets/`.
4. Pack it: `makeappx pack /d layout-<arch> /p BTCTickerJPY_<version>_<arch>.msix` on Windows, or Microsoft's `makemsix` tool on other systems.
- **Settings note**: the manifest does not disable file-system virtualization, so the Store version keeps its settings in its own private app folder and does not share `settings.txt` with the script / Install.bat app.
