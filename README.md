<div align="center">
  <img src="src/ScreenMarker.App/Assets/ScreenMarkerIconMaster.png" width="72" alt="">
  <h1>Markio</h1>
  <p><strong>Draw directly on your Windows 11 screen.</strong></p>
  <p>Mark up a presentation, point to a detail, or sketch an idea in a ruled notebook.</p>
  <p>
    <a href="#quick-start">Quick start</a> ·
    <a href="#watch-the-trailer">Watch the trailer</a> ·
    <a href="#build-on-windows">Build on Windows</a>
  </p>
  <img src="docs/media/markio/hero.webp" width="960" alt="A violet and apricot glass ink stroke suspended above two transparent panels">
</div>

## See Markio in action

| **Tools at your pointer** | **Draw over any ordinary app window** |
| --- | --- |
| ![Markio’s glass wheel showing drawing tools, nine colors, and stroke widths](docs/media/markio/tool-wheel.webp) | ![Orange ink underlining a presentation title, with an arrow pointing to an outlined card](docs/media/markio/screen-annotation.webp) |
| Hold **Left Alt** to open the wheel. Choose the pen, eraser, line, arrow, or rectangle. | Highlight a detail during a walkthrough. **Esc** returns keyboard focus to the previous app. |
| **Think on a ruled page** | **Try your first stroke** |
| ![A ruled notebook showing three hand-drawn boxes connected by arrows](docs/media/markio/notebook.webp) | ![The Markio getting-started guide introducing on-screen annotation](docs/media/markio/getting-started.webp) |
| Press **Alt+V** to open Notebook mode and sketch a flow. | The first-run guide has an isolated practice canvas. Reopen it from Settings at any time. |

<details>
<summary>See Settings and the practice canvas</summary>

| **Settings** | **Practice canvas** |
| --- | --- |
| ![Markio Settings showing theme, startup, and behavior controls](docs/media/markio/settings.webp) | ![Markio’s practice canvas with a curved apricot stroke](docs/media/markio/practice.webp) |
| Choose Light, Dark, or System, use the Windows accent, and customize shortcuts. | Try the controls before drawing over your desktop. |

</details>

## Quick start

1. Launch **Markio** on Windows 11.
2. Hold **Left Alt** and click a tool anywhere in its wedge. Release Alt and drag to draw.
3. Press **Esc** to leave drawing mode.

The gear at the center opens **Settings**. The notification-area icon offers Resume Drawing, Settings, Clear Drawings, and Exit.

| Action | Default control |
| --- | --- |
| Open the tool wheel | Hold **Left Alt** |
| Pen / Eraser | **Alt+D** / **Alt+E** |
| Choose a quick color while drawing | **1–9** |
| Adjust stroke width while drawing | **Mouse wheel** |
| Undo / Redo | **Alt+F** / **Alt+Z** |
| Toggle Notebook | **Alt+V** |

## Watch the trailer

<a href="docs/media/markio/trailer-preview.mp4"><img src="docs/media/markio/trailer-cover.webp" width="560" alt="Watch the Markio trailer. The title card reads Markio — Draw directly on your screen."></a>

[Trailer MP4](docs/media/markio/trailer-preview.mp4) · [English captions](docs/media/markio/trailer.en-US.vtt) · [English audio description](docs/media/markio/trailer-audio-description.en-US.mp3) · [Full-resolution media kit](https://github.com/MuathYasin000/ScreenMarker/releases/tag/markio-1.2.0-media)

Music by Scott Buckley. [Track and license details](docs/media/markio/trailer-music-credit.txt)

## Build on Windows

Use **Windows 11 x64** and the **.NET 10 SDK** specified in [global.json](global.json). The repository and solution use the original ScreenMarker name.

```powershell
git clone https://github.com/MuathYasin000/ScreenMarker.git
cd ScreenMarker
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release
```

```powershell
dotnet test ScreenMarker.sln -c Release
.\scripts\publish-portable.ps1
```

The portable build writes `ScreenMarker.exe` to `artifacts/publish/win-x64/`.

- [Architecture](docs/ARCHITECTURE.md) · [Development](docs/DEVELOPMENT.md)
- [Testing](docs/TESTING.md) · [Manual checklist](docs/MANUAL_TEST_CHECKLIST.md)
- [Release and Microsoft Store packaging](docs/RELEASE.md) · [Store listing copy and media guide](docs/STORE_MEDIA.md)
