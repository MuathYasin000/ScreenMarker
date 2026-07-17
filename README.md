# ScreenMarker

ScreenMarker is planned as a Windows 11 screen-annotation application that runs from the notification area and provides transparent multi-monitor drawing overlays, configurable global shortcuts, notebook mode, undo/redo, settings persistence, portable publishing, and installer packaging.

## Current Status

This repository is at Phase 12: packaging and release. The app can show transparent overlays, draw freehand strokes, erase existing annotations, drag lines/arrows/rectangles with live previews, undo/redo, clear drawings, register configurable global shortcuts on interactive launch, toggle an opaque ruled-paper notebook background across all overlay monitors, run from the notification area, launch minimized, enforce a single instance, synchronize per-user Windows startup registration from settings, edit persisted settings from the docked side panel, log lightweight startup diagnostics when enabled, refresh overlays after display changes and system resume, cleanly detach overlay input resources during shutdown, and publish a self-contained portable `win-x64` executable with release verification.

All planned implementation phases are complete. The main control surface is a fixed, non-scrollable docked side toolbar with icon buttons for tools and quick color swatches arranged in compact two-column groups. Its settings button expands an integrated settings panel instead of opening a separate window, and both surfaces use a vibrant multi-color dark theme with colorful tool glyphs. Its hide button removes the panel from the screen and leaves ScreenMarker available from the notification area. Selecting a drawing tool activates a transparent input shield so annotations can be drawn directly over the desktop and normal applications without entering notebook mode, while the toolbar stays accessible above the overlay. Global shortcuts are registered on the UI thread message queue so configured actions such as `Alt+D` for Pen and `Alt+C` for Clear work even when another application is foregrounded, with a local WPF key fallback when ScreenMarker itself has focus. High-load drawing favors smoothness over minimum memory use by caching frozen pens/brushes, batching finalized annotations into retained visual layers, and chunking in-progress pen previews so only a short live tail redraws while dragging. Installer generation is wired through WiX and is skipped with a prerequisite report on machines where the `wix` command is not installed.

## Repository Discovery Snapshot

Discovery was performed on 2026-06-27.

- Initial working directory: `C:\Users\LOQ\Documents\Codex\2026-06-27\files-mentioned-by-the-user-you`
- Existing checkout: no existing ScreenMarker Git repository was present under the Codex workspace.
- Created repository root: `C:\Users\LOQ\Documents\Codex\2026-06-27\files-mentioned-by-the-user-you\outputs\ScreenMarker`
- Git branch: `main`
- Existing files before Phase 0: only the Codex `outputs` and `work` folders in the projectless workspace.
- Installed .NET SDKs: `9.0.315`, `10.0.301`
- .NET host: `10.0.9`, x64
- Windows: Windows 11 Pro, build `26200`, x64
- Visual Studio: Visual Studio Community 2022 `17.14.35`
- Managed desktop workload: installed
- Windows SDKs: `10.0.22621.0`, `10.0.26100.0`
- Installer tools in PATH: no WiX, Inno Setup, or NSIS command-line tools found during Phase 0.

## Planned Solution

The planned solution is:

```text
ScreenMarker.sln
src/
  ScreenMarker.App/
  ScreenMarker.Core/
  ScreenMarker.Infrastructure/
  ScreenMarker.Rendering.Wpf/
tests/
  ScreenMarker.Core.Tests/
  ScreenMarker.Infrastructure.Tests/
  ScreenMarker.Rendering.Tests/
installer/
scripts/
docs/
artifacts/
```

Planned project references:

```text
ScreenMarker.App -> ScreenMarker.Core
ScreenMarker.App -> ScreenMarker.Infrastructure
ScreenMarker.App -> ScreenMarker.Rendering.Wpf
ScreenMarker.Infrastructure -> ScreenMarker.Core
ScreenMarker.Rendering.Wpf -> ScreenMarker.Core
ScreenMarker.Core.Tests -> ScreenMarker.Core
ScreenMarker.Infrastructure.Tests -> ScreenMarker.Core
ScreenMarker.Infrastructure.Tests -> ScreenMarker.Infrastructure
ScreenMarker.Rendering.Tests -> ScreenMarker.Core
ScreenMarker.Rendering.Tests -> ScreenMarker.Rendering.Wpf
```

No circular references are allowed.

## Build

Use:

```powershell
dotnet restore ScreenMarker.sln
dotnet build ScreenMarker.sln -c Release --no-restore
dotnet test ScreenMarker.sln -c Release --no-build
```

Or use the script wrappers:

```powershell
./scripts/restore.ps1
./scripts/build.ps1 -NoRestore
./scripts/test.ps1 -NoBuild
```

To regenerate the committed Windows app icon and DPI-aware tool cursors from their checked-in visual source:

```powershell
./scripts/generate-visual-assets.ps1
```

To run the WPF startup smoke test:

```powershell
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --smoke-test
```

To run the overlay startup smoke test:

```powershell
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --overlay-smoke-test
```

To run the notebook startup smoke test:

```powershell
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --notebook-smoke-test
```

To run the tray startup smoke test:

```powershell
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --tray-smoke-test
```

To run the settings-panel startup smoke test:

```powershell
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --settings-smoke-test
```

Tray behavior:

- Left-click the notification-area icon to restore the control window.
- Double-click the icon to resume freehand drawing.
- Right-click the icon for Resume Drawing, Settings, Clear Drawings, and Exit.
- The notification-area icon uses the ScreenMarker app icon.

Toolbar and shortcuts:

- The side toolbar docks to the right edge of the primary screen and shows all controls without scrolling.
- The Settings button expands the side panel with General, Drawing, Shortcuts, and System settings.
- The toolbar hide button removes the panel from the screen and keeps the app running in the notification area.
- The side toolbar remains usable while a drawing tool is active.
- Tool buttons expose Pen, Eraser, Line, Arrow, Rectangle, Notebook, Undo, Redo, Clear, Settings, and Exit.
- Four quick pen-thickness buttons show their stroke width directly in the icon and update the active drawing thickness.
- Mouse wheel up/down adjusts the active pen thickness while drawing on the overlay or while the toolbar has focus.
- Default global tool shortcuts include `Alt+D` Pen, `Alt+E` Eraser, `Alt+S` Line, `Alt+A` Arrow, `Alt+X` Rectangle, `Alt+V` Notebook, `Alt+C` Clear, `Alt+F` Undo, and `Alt+Z` Redo.
- Number keys `1` through `9` select the quick colors while drawing or while the toolbar has focus.
- `Escape` closes expanded settings and exits drawing/notebook mode on the first key-down, including immediately after `Alt+C`. A narrowly scoped native Escape capture exists only while the drawing input shield is active, suppresses Windows' built-in `Alt+Esc` application switch, and is removed after Escape key-up. The collapsed toolbar uses `WS_EX_NOACTIVATE`, and ScreenMarker restores keyboard focus only to the exact application remembered before drawing began, without requiring a mouse click or guessing another target.
- Active drawing/notebook mode acts as an input shield: the transparent overlay receives pointer input for drawing instead of letting clicks pass through to apps underneath. Desktop drawing does not require notebook mode, and video or other running content continues to play.
- Active drawing previews use the configured active frame-rate limit, which defaults to 144 FPS. Freehand pen previews commit older points into retained preview chunks and redraw only a short live tail while dragging.
- A single pen click creates a visible dot without requiring pointer movement.
- The eraser tool removes touched annotations directly on the overlay; one drag is committed as one undoable erase action.
- The mouse cursor changes by active tool through a cohesive, DPI-aware professional cursor family for Pen/notebook, Eraser, Line, Arrow, and Rectangle.

Portable publishing:

```powershell
./scripts/publish-portable.ps1
```

Release verification:

```powershell
./scripts/verify-release.ps1
```

Installer packaging:

```powershell
./scripts/package-installer.ps1
```

## Documentation

- Architecture: `docs/ARCHITECTURE.md`
- Development: `docs/DEVELOPMENT.md`
- Testing: `docs/TESTING.md`
- Release: `docs/RELEASE.md`
- Manual test checklist: `docs/MANUAL_TEST_CHECKLIST.md`
- Implementation status: `docs/progress/IMPLEMENTATION_STATUS.md`
- Architecture decisions: `docs/decisions/`
