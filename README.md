<div align="center">
  <img src="src/ScreenMarker.App/Assets/ScreenMarkerIconMaster.png" width="80" alt="">
  <h1>ScreenMarker</h1>
  <p><strong>Draw directly on your Windows screen.</strong></p>
  <p>Hold Left Alt to choose a tool. Mark up a presentation, sketch over an app, or open a ruled notebook.</p>
  <p>
    <a href="#quick-start">Quick start</a> ·
    <a href="#preview">Preview</a> ·
    <a href="#build-and-test">Build and test</a>
  </p>
  <img src="docs/images/wheel-light.png" width="318" alt="The ScreenMarker wheel in light mode, with the Rectangle tool highlighted">
  <img src="docs/images/wheel-dark.png" width="318" alt="The ScreenMarker wheel in dark mode, showing the six tools, color swatches, and stroke widths">
</div>

## Quick start

1. Launch ScreenMarker on Windows 11. The first-run guide includes a practice canvas.
2. Hold **Left Alt** and click a tool anywhere in its wedge. Drag on the screen to draw.
3. Press **Esc** to exit drawing and return keyboard focus to the previous app.

The gear in the center opens Settings. The notification-area icon gives you access to the wheel, drawings, and app controls. If you are starting with this repository, follow the [Windows build steps](#build-and-test).

| While drawing | Control |
| --- | --- |
| Choose a color | **1–9** |
| Change stroke width | **Mouse wheel** |
| Switch to Pen or Eraser | **Alt+D** or **Alt+E** |
| Undo or redo | **Alt+F** or **Alt+Z** |
| Toggle Notebook | **Alt+V** |

The wheel also includes Line, Arrow, Rectangle, Clear, and Exit Drawing. You can customize global shortcuts in **Settings → Shortcuts**.

## Preview

The Liquid Glass theme pairs cool porcelain and ink violet with apricot highlights. It supports light and dark mode, Windows accent colors, and system accessibility preferences.

<p align="center">
  <img src="docs/images/getting-started.png" width="700" alt="The first-run guide introduces the Alt wheel alongside violet artwork showing a handwritten annotation">
</p>

<details>
<summary>See the practice canvas, Settings, and tray menu</summary>

<p align="center">
  <img src="docs/images/practice-dark.png" width="700" alt="The dark-mode practice page with a handwritten stroke">
</p>
<p align="center">
  <img src="docs/images/settings-dark.png" width="488" alt="Expanded Settings in dark mode">
  <img src="docs/images/tray-dark.png" width="158" alt="Tray menu with Resume Drawing, Settings, Clear Drawings, and Exit">
</p>

</details>

## Build and test

Use **Windows 11 x64** and the **.NET 10 SDK** specified in [global.json](global.json).

```powershell
git clone https://github.com/MuathYasin000/ScreenMarker.git
cd ScreenMarker
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release
```

```powershell
dotnet test ScreenMarker.sln -c Release
.\scripts\publish-portable.ps1
```

The portable build writes `ScreenMarker.exe` to `artifacts/publish/win-x64/`. See the [release guide](docs/RELEASE.md) for MSI and MSIX packaging.

## Documentation

- [Architecture](docs/ARCHITECTURE.md) and [development setup](docs/DEVELOPMENT.md)
- [Testing](docs/TESTING.md) and the [manual checklist](docs/MANUAL_TEST_CHECKLIST.md)
- [Implementation status](docs/progress/IMPLEMENTATION_STATUS.md)
