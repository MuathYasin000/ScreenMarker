# Release

## Release Goals

A Markio release must provide:

- A Release build with zero errors.
- Passing automated tests.
- A portable self-contained `win-x64` executable.
- An installer executable where installer tooling is available.
- Accurate version metadata.
- Accurate build, test, run, and release documentation.
- No fabricated code signing.

## Portable Publish Strategy

Portable publishing targets `win-x64` and uses self-contained single-file output:

```powershell
./scripts/publish-portable.ps1
```

Equivalent direct command:

```powershell
dotnet publish src/ScreenMarker.App/ScreenMarker.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:DebugType=None -p:DebugSymbols=false -p:PublishReadyToRun=false -o artifacts/publish/win-x64
```

The expected executable is:

```text
artifacts/publish/win-x64/ScreenMarker.exe
```

Release verification confirms the executable exists, metadata is present, settings files are not incorrectly embedded as mutable defaults, and a smoke-test instance launches and exits cleanly:

```powershell
./scripts/verify-release.ps1
```

The executable uses a multi-size icon with a luminous ink stroke on a violet tile. `scripts/generate-visual-assets.ps1` draws each size and generates `ScreenMarkerIconMaster.png` for the introduction and Store logos. The tray uses the executable icon in a single-file portable build.

## Microsoft Store packaging

Use the package identity, publisher values, and reserved app name from Partner Center when preparing a paid listing. Run the packaging script in Windows PowerShell with the Windows SDK installed.

```powershell
.\scripts\package-store.ps1 -IdentityName 'PartnerCenter.PackageName' -Publisher 'CN=PartnerCenterPublisherId' -PublisherDisplayName 'Publisher name' -AppDisplayName 'Reserved app name' -PackageVersion '1.1.0.0'
```

The script emits an unsigned self-contained x64 MSIX in `artifacts/store/`. The Store route provides Microsoft-hosted distribution, updates, and paid price tiers. The Store submission needs the real identity and price selection. [Microsoft Store distribution](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/choose-distribution-path) · [MSIX pricing and availability](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/price-and-availability)

Before submitting, sign a test build for a clean Windows environment and verify install, upgrade, uninstall, the first-run guide, tray, hotkeys, and overlays. Verify startup registration under package identity, since the portable app uses the per-user Run key. Validate the package with the Windows App Certification Kit and fill out the Store's full-trust capability declaration for desktop annotation. [MSIX packaging for desktop apps](https://learn.microsoft.com/en-us/windows/msix/desktop/desktop-to-uwp-manual-conversion)

See the [Store listing copy and media guide](STORE_MEDIA.md) for the description, screenshots, artwork, and trailer files.

## Installer Strategy

Phase 0 and Phase 12 did not find WiX, Inno Setup, or NSIS command-line tools in PATH.

The installer path is a reproducible committed WiX v4 definition under `installer/ScreenMarker.wxs`. If the `wix` command is available, run:

```powershell
./scripts/package-installer.ps1
```

If WiX cannot be found in the local environment, the packaging script writes `artifacts/installer/installer-prerequisite.txt` and exits without downloading opaque executable tooling.

Installer requirements:

- Per-user installation by default.
- Start menu shortcut.
- Optional desktop shortcut through `INSTALLDESKTOPSHORTCUT=1`.
- Uninstall.
- Upgrade.
- Optional start-with-Windows registration through `STARTWITHWINDOWS=1`.
- User settings are stored outside the install directory and are preserved by default.

## Code Signing

Code signing requires a real private signing certificate and is not available in this repository. The release process documents the signing shape, but it must not claim unsigned binaries are signed.

Example signing command once a real certificate is available:

```powershell
signtool sign /fd SHA256 /tr http://timestamp.digicert.com /td SHA256 /a artifacts/publish/win-x64/ScreenMarker.exe
```

## Release Scripts

The following scripts are implemented:

- `scripts/restore.ps1`
- `scripts/build.ps1`
- `scripts/test.ps1`
- `scripts/run.ps1`
- `scripts/publish-portable.ps1`
- `scripts/package-installer.ps1`
- `scripts/verify-release.ps1`

Script outputs are written under:

- `artifacts/publish/win-x64/`
- `artifacts/installer/`
- `artifacts/logs/`
- `artifacts/test-results/`

## Clean Clone Verification

From a clean clone on Windows with .NET SDK `10.0.301` or a compatible stable .NET 10 SDK:

```powershell
dotnet restore ScreenMarker.sln
dotnet build ScreenMarker.sln -c Release --no-restore
dotnet test ScreenMarker.sln -c Release --no-build
./scripts/verify-release.ps1
```

WiX is required only for generating an installer executable. Without WiX, release verification still passes and reports installer packaging as skipped.
