# ScreenMarker Installer

ScreenMarker uses a committed WiX v4 installer definition at `installer/ScreenMarker.wxs`.

Build the portable application first:

```powershell
./scripts/publish-portable.ps1
```

Then build the installer:

```powershell
./scripts/package-installer.ps1
```

If the `wix` command is not installed, the script writes `artifacts/installer/installer-prerequisite.txt` and exits without downloading tools. Install WiX v4 or later, then re-run the script.

Installer public properties:

- `INSTALLDESKTOPSHORTCUT=1` creates a desktop shortcut.
- `STARTWITHWINDOWS=1` writes the per-user startup Run value.

The installer installs per-user under `%LOCALAPPDATA%\Programs\ScreenMarker`. User settings are stored separately under the ScreenMarker app-data folder and are preserved by default on uninstall.
