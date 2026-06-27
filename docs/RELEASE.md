# Release

## Release Goals

The completed ScreenMarker release must provide:

- A Release build with zero errors.
- Passing automated tests.
- A portable self-contained `win-x64` executable.
- An installer executable where installer tooling is available.
- Accurate version metadata.
- Accurate build, test, run, and release documentation.
- No fabricated code signing.

## Portable Publish Strategy

Portable publishing will target `win-x64` and use self-contained single-file output:

```powershell
dotnet publish src/ScreenMarker.App/ScreenMarker.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o artifacts/publish/win-x64
```

The release verification script must confirm the expected executable exists, metadata is present, settings files are not incorrectly embedded as mutable defaults, and a smoke-test instance can launch and close cleanly.

## Installer Strategy

Phase 0 did not find WiX, Inno Setup, or NSIS command-line tools in PATH.

The preferred installer path is a reproducible committed installer definition under `installer/`, using a stable, pinned WiX Toolset version through a local .NET tool manifest if that proves available and suitable. If WiX cannot produce the required installer executable in the local environment, the packaging script must report the missing prerequisite clearly rather than downloading opaque executable tooling without permission.

Installer requirements:

- Per-user installation by default.
- Start menu shortcut.
- Optional desktop shortcut.
- Uninstall.
- Upgrade.
- Optional start-with-Windows choice.
- Clean preservation or removal choice for user settings.

## Code Signing

Code signing requires a real private signing certificate and is not available in this repository. The release process must document the exact signing command once a certificate is provided, but it must not claim unsigned binaries are signed.

## Release Scripts

The following scripts are planned:

- `scripts/restore.ps1`
- `scripts/build.ps1`
- `scripts/test.ps1`
- `scripts/run.ps1`
- `scripts/publish-portable.ps1`
- `scripts/package-installer.ps1`
- `scripts/verify-release.ps1`

Script outputs are planned under:

- `artifacts/publish/win-x64/`
- `artifacts/installer/`
- `artifacts/logs/`
- `artifacts/test-results/`
