# Architecture

Markio is a Windows 11 WPF desktop application targeting .NET 10. The solution and internal compatibility identifiers use the ScreenMarker name. The architecture separates domain state, persistence/native services, WPF rendering, and application composition.

## Project Graph

```text
ScreenMarker.App
  -> ScreenMarker.Core
  -> ScreenMarker.Infrastructure
  -> ScreenMarker.Rendering.Wpf

ScreenMarker.Infrastructure
  -> ScreenMarker.Core

ScreenMarker.Rendering.Wpf
  -> ScreenMarker.Core

ScreenMarker.Core.Tests
  -> ScreenMarker.Core

ScreenMarker.Infrastructure.Tests
  -> ScreenMarker.Core
  -> ScreenMarker.Infrastructure

ScreenMarker.Rendering.Tests
  -> ScreenMarker.Core
  -> ScreenMarker.Rendering.Wpf
```

`ScreenMarker.Core` must not reference WPF types. `ScreenMarker.Rendering.Wpf` owns WPF-specific visuals and pointer processing. `ScreenMarker.Infrastructure` owns JSON persistence, migrations, logging, startup registration, import/export, and native Windows services that are not rendering-specific. `ScreenMarker.App` is the composition root and user-facing shell.

## Runtime Components

- Application host: WPF startup, dependency injection, single-instance coordination, lifetime management.
- Navigation wheel: pointer-centered WPF control surface with tool segments, quick colors, pen thicknesses, and history actions.
- Tray shell: notification-area icon, context menu, minimize/restore behavior, shutdown.
- Settings shell: MVVM Settings view expanded from the center of the navigation wheel inside the same WPF window.
- Overlay coordinator: monitor discovery, overlay-window lifecycle, display and DPI changes.
- Drawing session: current tool, active preview, cancellation, finalization, undo/redo integration.
- Retained renderer: one finalized visual per drawing element or another measured efficient grouping, plus one active-preview visual.
- Hotkey service: global registrations, duplicate checks, partial native-failure reporting, clean unregister.
- Settings service: validated defaults, atomic JSON writes, backup/recovery, migrations, debounced saves.

## Liquid Glass navigation and appearance

The navigation shell belongs to ScreenMarker.App. A passive Left Alt observer starts a 150 ms dispatcher timer and cancels it on another key. It passes the native key messages through to Windows so registered Alt shortcuts, normal Alt taps, and AltGr retain their usual paths.

The wheel uses a separate layered shell HWND with per-pixel transparency for the antialiased segments and open spaces. The shell keeps `WS_EX_NOACTIVATE` and returns `MA_NOACTIVATE` while showing the wheel. The settings gear expands Settings in that same HWND and permits intentional activation for keyboard input. Closing Settings restores the external foreground window where appropriate.

Fixed tool hit areas extend from the hub to the rim with shared edges between adjacent sectors. The wedge artwork fans out independently, keeping those targets steady through the opening. The shell becomes click-through as soon as dismissal begins, and tool selection hides it before drawing starts. Drawing shortcuts execute immediately, then queue a confirmation in a reusable non-activating, click-through window beside the pointer. The drawing input controller reports keyboard palette selections to the shell through an event.

Freehand preview keeps the last accepted sample as the distance reference while the tail follows the pointer. A high-resolution clock enforces the configured preview frame limit. If a move arrives before the next eligible frame, the overlay submits the latest preview on a composition frame even if the pointer has stopped.

The rectangular toolbar spike tested both documented DWM Desktop Acrylic and the compatibility composition attribute on an inactive HWND. The former stayed flat on the verified Windows build. The latter picked up the backdrop but works on a rectangular surface. The segmented wheel uses a one-time, in-memory desktop sample, reduced in size and clipped to its glass regions. It refreshes when opened. The tray menu blends a similar sample into its tinted surface and keeps the native NotifyIcon menu behavior. Native-caption notice windows can request DWM Desktop Acrylic and native corner rounding. With transparency disabled, high contrast enabled, an unsupported Windows build, or a remote session, the navigation shell uses solid colors.

`Themes/LiquidGlass.xaml` defines shared brushes, type, surfaces and common controls. `Themes/SettingsControls.xaml` defines the Settings control templates. The app applies the system appearance, user-selected Light or Dark mode, and optional Windows accent through its WPF resources. The shell reads Windows Animation effects before running motion. The overlay project retains its existing layered HWNDs, drawing visuals, input capture and rendering pipeline.

The app creates the Settings control on first use. The welcome window uses a local practice canvas and saves a completion marker alongside the user's settings. The glass preview normally scales the desktop region into a 42-pixel sample in native GDI, with the existing capture path available if the display driver cannot perform the direct copy.

The appearance resources define separate light and dark edge gradients and button states. Accent text is blended against its target surface until it meets the contrast target. Color roles also drive the WinForms tray renderer and supported native captions. Windows contrast themes use system colors, and the introduction uses a single content column when the window is narrow.

The phase notes below describe the behavior implemented at the time of each phase.

## Phase 1 Foundation

The initial solution foundation is implemented:

- `ScreenMarker.App` owns WPF startup, the composition root, `MainWindow`, and `MainViewModel`.
- `ScreenMarker.Core` owns `ScreenMarkerIdentity`, the shared product identity value used by the app and infrastructure.
- `ScreenMarker.Infrastructure` owns `IUserDataPathProvider` and its per-user local-app-data path implementation.
- `ScreenMarker.Rendering.Wpf` owns rendering diagnostics abstractions and the WPF render-tier provider.
- Tests cover identity, path composition, and rendering-tier value validation.

Overlay windows, drawing tools, settings persistence, tray behavior, hotkeys, notebook mode, publishing, and installer packaging are intentionally not implemented in Phase 1.

## Phase 2 Foundation

The domain and settings foundation is implemented:

- Geometry primitives: `CanvasPoint`, `CanvasRect`, `ColorRgba`, and `DrawingStyle`.
- Immutable drawing elements: freehand stroke, line, arrow, and rectangle.
- Tool registration through `ToolRegistry` and stable tool identifiers.
- Shortcut data through `HotkeyGesture`, modifier/key enums, parsing, formatting, and internal conflict detection.
- Settings models for appearance, drawing, rendering, history, notebook, behavior, and keyboard shortcuts.
- Settings validation through `AppSettingsValidator`.
- JSON settings persistence with atomic write, backup recovery, and schema-version normalization.
- Shortcut profile export/import with unknown future actions ignored and duplicate conflicts rejected.

Overlays, command history, input handling, tray behavior, global registration through `RegisterHotKey`, notebook rendering, and packaging are intentionally not implemented in Phase 2.

## Phase 3 Command History

The command-history foundation is implemented in `ScreenMarker.Core.History`:

- `DrawingCanvasState` stores immutable snapshots of completed drawing elements.
- `IDrawingCommand` defines execute and undo behavior.
- `AddDrawingElementCommand` adds one finalized element as one undoable action.
- `ClearCanvasCommand` clears the canvas and restores the cleared snapshot on undo.
- `CommandHistory` manages bounded undo/redo stacks, redo invalidation after new actions, and trimming when history limits shrink.

Command history stores domain elements and commands, not rendered WPF objects.

## Phase 4 Overlay Foundation

The overlay and monitor foundation is implemented in `ScreenMarker.Rendering.Wpf`:

- `Win32MonitorEnumerator` enumerates physical monitors through `EnumDisplayMonitors` and `GetMonitorInfo`.
- Per-monitor DPI is read through `GetDpiForMonitor` with a safe 96-DPI fallback.
- `OverlayWindow` creates one transparent, borderless, topmost WPF window per monitor.
- Native extended window styles add click-through, layered, tool-window, and no-activate behavior while idle.
- `OverlayCoordinator` owns overlay lifetime, display-settings refresh, and clean disposal.
- The app project declares Per-Monitor V2 DPI awareness through `ApplicationHighDpiMode`.
- `--overlay-smoke-test` creates and disposes overlay windows from the Release build.

Phase 4 overlays are visually transparent and idle/click-through only. Drawing input and rendered annotation visuals start in later phases.

## Phase 5 Retained Rendering And Freehand Pen

The retained rendering and freehand pen path is implemented:

- `FreehandStrokeProcessor` filters minimum-distance samples and applies deterministic moving-average smoothing.
- `OverlayVisualHost` hosts retained `DrawingVisual` instances.
- `WpfDrawingElementRenderer` renders freehand strokes as frozen `StreamGeometry` through WPF drawing visuals.
- `OverlayDrawingController` switches overlays between idle click-through and interactive drawing mode.
- Mouse input is captured on the active overlay window, previewed during movement, finalized into a domain `FreehandStrokeElement`, and pushed through `CommandHistory`.
- Escape cancels active drawing mode while an overlay has focus.
- The main control panel exposes Pen, Undo, Redo, Clear, and Exit commands until global shortcuts and tray controls arrive.

Stylus input that WPF promotes through mouse events works through the same path; direct pressure-sensitive stylus data is still scheduled for a later refinement.

## Phase 6 Shape Tools

Line, arrow, and rectangle tools are implemented:

- `ArrowheadGeometryCalculator` creates stable arrow wings for horizontal, vertical, diagonal, reversed, and short-arrow cases.
- `WpfDrawingElementRenderer` renders lines, arrows, and rectangles.
- `OverlayDrawingController` handles drag previews and finalization for line, arrow, and rectangle modes.
- Shape finalization goes through `CommandHistory`, so undo/redo behavior is consistent with freehand strokes.
- The control panel exposes Pen, Line, Arrow, Rect, Undo, Redo, Clear, and Exit commands.

## Phase 7 Global Shortcuts

Global shortcut registration is implemented:

- `GlobalHotkeyService` registers shortcuts with `RegisterHotKey` and unregisters through `UnregisterHotKey`.
- Internal duplicate detection rejects conflicting ScreenMarker shortcut assignments before native registration.
- External/native registration failures are reported per action while successfully registered shortcuts remain active.
- Escape remains local-only while ScreenMarker is idle. While the drawing input shield is active, `EscapeKeyCaptureService` installs a narrow `WH_KEYBOARD_LL` hook that handles and suppresses only Escape, including when Alt has not yet been released. This avoids invoking Windows' standard `Alt+Esc` application-switch accelerator; every unrelated key is passed immediately to `CallNextHookEx`.
- `MainWindow` routes `WM_HOTKEY` messages to drawing actions.
- Automated smoke tests skip global shortcut registration to avoid stealing real user/system shortcuts during CI-like runs.

## Phase 8 Notebook Mode

Notebook mode is implemented in `ScreenMarker.Rendering.Wpf.Notebook`:

- `INotebookTheme`, `NotebookThemeDescriptor`, and `NotebookThemeRegistry` define the theme abstraction and lookup model.
- `DefaultRuledNotebookTheme` renders an opaque off-white page, blue horizontal rules, a red left margin, and a subtle procedural paper texture using cached frozen WPF resources.
- `OverlayWindow` owns a dedicated notebook background element behind the retained drawing visual host, preserving the existing retained drawing model.
- `OverlayDrawingController` toggles notebook mode from the UI and the `Alt+V` shortcut, reapplies notebook state when monitor overlays are recreated, and keeps current drawing tools compatible with notebook mode.
- Escape cancels an unfinished stroke or shape first. When no action is active, Escape exits notebook mode and restores the transparent click-through overlay.
- Drawings made in notebook mode use the same virtual-desktop drawing canvas as transparent overlay annotations and are preserved after exiting notebook mode.

## Phase 9 Tray And Lifecycle

Tray and process lifecycle behavior is implemented:

- `TrayIconService` owns one `System.Windows.Forms.NotifyIcon`, a context menu, click behavior, and clean disposal.
- The tray menu includes Resume Drawing, Settings, Clear Drawings, and Exit. Settings restores the control window with the integrated settings panel expanded.
- `ApplicationLifecycleService` centralizes restore and explicit shutdown requests so close/minimize-to-tray behavior does not fight WPF shutdown.
- `MainWindow` hides to tray on minimize or close when `Behavior.MinimizeToTray` is enabled and a tray icon is available.
- `StartupOptions` supports `--minimized` and `--tray-smoke-test`.
- `SingleInstanceService` uses a named mutex for ownership and a named pipe activation signal so second launches restore the first instance and then exit.
- `StartupRegistrationService` writes/removes the per-user HKCU Run entry with a quoted executable path and `--minimized`, and can detect stale registered paths.
- App startup loads settings asynchronously before creating the main window, applies startup registration only in normal interactive launches, and skips hotkeys/registry/single-instance behavior during automated smoke tests.

## Phase 10 Settings Interface

The settings interface is implemented in `ScreenMarker.App.Settings`:

- `SettingsPanel` is a WPF MVVM settings surface embedded into the docked side toolbar with General, Drawing, Shortcuts, and System tabs.
- `SettingsViewModel` loads from `AppSettingsProvider`, auto-saves changed settings through `ISettingsStore`, and applies runtime pen style, history limit, hotkey registration, and startup-registration changes.
- General settings edit start-with-Windows, launch-minimized, and minimize-to-tray behavior.
- General and Drawing settings edit pen color, thickness, opacity, smoothing, undo-history limits, notebook behavior, and startup/tray behavior.
- Shortcut settings capture shortcut key presses into `HotkeyGesture`, require confirm/cancel for pending edits, detect internal conflicts, report external registration failures, restore defaults, and import/export shortcut profiles.
- System settings edit rendering quality, hardware acceleration preference, active frame-rate limit, diagnostics, auto-save, and data-folder access.
- `--settings-smoke-test` opens the integrated settings panel from the Release build.

## Phase 11 Performance And Reliability

Performance and reliability hardening is implemented across rendering, infrastructure, and startup:

- `OverlayDrawingDiagnostics` captures retained drawing element counts, point counts, active tool mode, and notebook state without requiring live WPF rendering.
- `DiagnosticsLogWriter` writes sanitized tab-delimited diagnostics entries under the per-user ScreenMarker data folder when diagnostics are enabled.
- Startup diagnostics record app/process memory context, WPF rendering tier, hardware-acceleration availability, rendering settings, monitor bounds/DPI, and retained drawing counts.
- Fatal startup failures are written to the diagnostics log when the dependency-injection container is available, even if optional startup diagnostics are disabled.
- Diagnostics failures are treated as non-fatal startup conditions and are limited to recoverable file/native diagnostics errors.
- `OverlayCoordinator` refreshes and re-shows overlays after `SystemEvents.DisplaySettingsChanged` and after `PowerModes.Resume`, marshaling work back to the WPF dispatcher when required.
- `OverlayDrawingController` is disposable, unregisters coordinator/window event subscriptions, releases active mouse capture, and clears active preview state during shutdown.
- Large retained drawing-state diagnostics are covered by automated tests using 5,000 finalized simple drawing objects.

## Phase 12 Packaging And Release

Release packaging is implemented through project metadata, scripts, and installer definition files:

- `ScreenMarker.App` defines release metadata, stable version `1.0.0`, product/company metadata, `win-x64` as the primary runtime identifier, and a committed application icon.
- `scripts/restore.ps1`, `build.ps1`, `test.ps1`, and `run.ps1` provide reproducible developer commands.
- `scripts/publish-portable.ps1` produces a self-contained single-file portable executable under `artifacts/publish/win-x64/`.
- `scripts/verify-release.ps1` runs restore/build/tests/publish, checks published executable metadata, verifies no mutable `settings.json` is embedded in the publish output, launches the published executable with `--smoke-test`, and writes a release-verification summary under `artifacts/logs/`.
- `installer/ScreenMarker.wxs` defines a WiX v4 per-user installer under `%LOCALAPPDATA%\Programs\ScreenMarker` with Start menu shortcut support and optional public properties for desktop shortcut and start-with-Windows registration.
- `scripts/package-installer.ps1` builds the WiX installer when the `wix` command is available. When WiX is absent, it writes a prerequisite report under `artifacts/installer/` and does not download installer tooling.

## Post-Release Toolbar And Input Refinement

The control surface has been refined after the planned phases:

- `MainWindow` is a topmost docked side toolbar with icon-only controls, quick color swatches, and a hide-to-tray button.
- `OverlayColorPalette` defines the shared quick palette used by the toolbar and keyboard number shortcuts.
- Number keys `1` through `9`, including numpad variants, change the active drawing color while a drawing tool or notebook mode is active.
- Interactive overlays remove `WS_EX_TRANSPARENT` and `WS_EX_NOACTIVATE`, request keyboard focus, and use a 1-alpha WPF input surface so drawing receives pointer events while underlying applications keep running visually.
- Idle overlays keep click-through and no-activate behavior.
- The docked toolbar reasserts its topmost order after toolbar clicks and global-hotkey activations, so it remains usable while the transparent drawing overlay is active.
- Escape exits drawing and notebook mode immediately rather than only canceling the current preview.
- Overlay cursors are updated per active tool so the pointer reflects pen, line/arrow aiming, or rectangle drag behavior.

## Post-Release Toolbar Visibility Refinement

The toolbar has been refined further after user testing:

- `MainWindow` now uses a fixed-height, non-scrollable toolbar layout that shows every tool and color without a scroll viewer.
- The toolbar hide button raises a view-model request handled by the shell window, hiding the panel from the screen while leaving ScreenMarker running in the notification area.
- The tray service uses the committed ScreenMarker icon in development output and falls back to the published executable's associated icon for single-file portable builds.
- Toolbar z-order is reasserted through `SetWindowPos` with `SWP_NOACTIVATE`, avoiding focus stealing while keeping the panel reachable above notebook mode overlays.
- Undo and redo toolbar icons use centered mirrored curved-arrow paths.

## Post-Release Settings And Smooth Drawing Refinement

The latest user-driven refinement keeps the same project boundaries while improving the daily drawing feel:

- The standalone settings window/service was removed from application composition; the toolbar settings button now expands the embedded `SettingsPanel`.
- `ApplicationLifecycleService.ShowSettingsPanel` restores the toolbar and expands settings from the tray menu.
- `OverlayVisualHost.SetActivePreview` swaps only the active preview visual during pointer movement, avoiding full retained-visual rebuilds for every sampled point.
- `OverlayDrawingController` rate-limits preview rendering, filters preview samples with the configured point distance, and applies saved smoothing/spacing settings at startup and after settings saves.
- Hotkey registration now preserves successful native registrations when another shortcut is already owned by Windows or another app, and the settings panel reports unavailable shortcuts as warnings.
- Escape closes the expanded settings panel before falling back to drawing/notebook exit, while shortcut-edit text boxes can still record Escape deliberately.

## Post-Release Toolbar Layout And Hotkey Routing Refinement

The latest toolbar and input refinement keeps the existing MVVM and rendering boundaries:

- `MainWindow` binds the toolbar width explicitly and synchronizes the native window width when the embedded settings panel opens or closes, preventing a blank expanded region from remaining beside the toolbar.
- Tool and action buttons are arranged in compact two-column groups with layout rounding and snapped pixels, while the quick color swatches stay in a three-column grid.
- Global hotkeys are registered with `RegisterHotKey` against the WPF UI thread message queue by passing a null window handle, and `ComponentDispatcher.ThreadFilterMessage` routes queued `WM_HOTKEY` messages to `GlobalHotkeyService`.
- The normal `HwndSource` hook remains in place for window-targeted messages, but interactive launches apply shortcuts through the thread target so `Alt+D`, `Alt+C`, and the other configured actions work while another application is foregrounded.
- Tool activation uses the existing visible overlay windows without forcing a full retained-scene render when the overlays are already visible, reducing tool-switch latency for Arrow, Line, Rectangle, and Pen.

## Post-Release High-Load Rendering Refinement

The latest performance refinement intentionally spends more memory to keep drawing smooth as annotations accumulate:

- `OverlayVisualHost` batches finalized drawing elements into cached retained `DrawingVisual` layers of 256 elements instead of keeping one WPF child visual per annotation.
- Unchanged finalized layers are reused when new drawings are appended, so finalizing another stroke does not recreate every existing geometry.
- `WpfDrawingElementRenderer` caches frozen pens and brushes by style and draws freehand `StreamGeometry` segments with a streaming loop, avoiding a full point-array allocation on every preview frame.
- `DrawingCanvasState` appends and imports elements with direct array/list construction and hash-based duplicate checks, reducing avoidable high-load history overhead while preserving immutable state snapshots.
- Large-scene tests cover 5,000 finalized drawing elements and verify that they collapse into a small number of retained visual layers.

## Post-Release Preview Rate And Thickness Controls

The latest toolbar/input refinement keeps quick drawing changes in the docked panel:

- `OverlayDrawingController` uses a configured active preview frame-rate limit with a 144 FPS default and clamps accepted runtime values to the validated 15-240 FPS range.
- App startup and settings saves apply `Rendering.ActiveFrameRateLimit` to the drawing controller, so the runtime preview limiter matches the persisted setting.
- `MainViewModel` exposes four transient quick pen-thickness options, and `MainWindow` renders them as icon buttons whose visible stroke widths match the thickness they apply.
- Quick thickness changes update the active drawing style immediately through `IOverlayDrawingController.SetDrawingThickness`; persisted startup thickness remains controlled by the settings panel.

## Post-Release Stable Active Preview Refinement

The latest lag fix keeps live drawing updates inside the retained WPF rendering model:

- `OverlayVisualHost.RenderActivePreview` redraws preview content into a cached active `DrawingVisual` rather than removing one preview child and adding another during pointer movement.
- `OverlayVisualHost.ClearActivePreview` detaches and clears the cached preview drawing when a preview is canceled or finalized, while finalized layers remain cached separately.
- `WpfDrawingElementRenderer` exposes draw-into-existing-context preview methods so the controller can update the active preview without allocating a new preview visual each frame.
- `OverlayDrawingController.RenderPreview` uses the in-place preview path for freehand, line, arrow, and rectangle previews.
- Rendering tests verify that repeated active-preview updates keep the same visual child and stable child count.

## Post-Release Chunked Freehand Preview Refinement

The latest pen-lag fix keeps long in-progress strokes from becoming progressively more expensive while dragging:

- `OverlayDrawingController` commits stable freehand preview points into retained 128-point preview chunks and keeps a 32-point live tail for high-frequency redraws.
- `OverlayVisualHost.AppendActivePreviewChunk` inserts retained freehand preview chunks below the live tail preview and clears them with the rest of the active preview.
- `WpfDrawingElementRenderer` can render or draw bounded stroke-preview segments, so the controller no longer needs to rebuild geometry for every point in a long active stroke on each frame.
- Style changes during an active stroke clear committed preview chunks and restart the chunked preview from the current drawing style.
- Tests guard preview chunk ordering, cleanup, and the controller wiring that keeps the freehand preview chunked.

## Post-Release Eraser Tool Refinement

The latest toolbar/input refinement adds an undoable eraser tool:

- `ToolIds.Eraser`, `ToolRegistry`, `OverlayToolMode.Eraser`, `IOverlayDrawingController.ActivateEraser`, and `MainViewModel.EraserCommand` expose the tool through existing MVVM and settings/shortcut infrastructure.
- `MainWindow` adds an icon-only eraser button beside the pen button; custom shortcut routing can activate it when the user assigns an eraser shortcut in settings.
- `DrawingElementHitTester` performs geometry-aware eraser hit testing for freehand strokes, lines, arrows, and rectangle edges while staying in `ScreenMarker.Core`.
- `RemoveDrawingElementsCommand` removes one or more touched elements as one undoable command and restores erased elements to their original order on undo.
- `OverlayDrawingController` hides newly erased elements immediately during a drag and commits the batched removal when the mouse is released.

## Post-Release Input Sensitivity Refinement

The latest input refinement makes first key presses and first pointer clicks count more consistently:

- `MainWindow` handles local WPF key messages as a fallback for configured shortcuts when ScreenMarker itself has focus, while the existing native `RegisterHotKey` path remains responsible when other applications are foregrounded.
- `GlobalHotkeyService` applies `MOD_NOREPEAT` to normal global shortcuts so a held `Alt+C` cannot flood the top of the UI message queue with repeated clear actions.
- `OverlayDrawingController.InputCaptureStateChanged` lets `MainWindow` enable native Escape capture synchronously when the input shield activates. If drawing exits on Escape key-down, hook removal is deferred only until the matching key-up so neither half of the system `Alt+Esc` chord leaks to Windows; disposal always removes an installed hook.
- Escape handling closes the expanded settings panel and exits drawing/notebook mode on the first key-down. The scoped hook pauses only while a shortcut-capture text box owns keyboard focus, so that field can still record Escape deliberately; focus loss restores capture when drawing remains active, and idle applications keep normal ownership of Escape.
- The collapsed toolbar carries `WS_EX_NOACTIVATE`, so choosing tools, colors, and thicknesses does not replace the user's foreground application before an overlay captures it. Opening the integrated settings panel temporarily permits activation for text entry and restores no-activate behavior when settings close.
- `ForegroundWindowService` captures the valid visible external foreground window before the overlay activates. After the input shield returns to click-through/no-activate mode, `MainWindow` uses the documented Win32 foreground activation API to restore keyboard input to that exact application; stale, hidden, minimized, and ScreenMarker-owned handles are rejected, and no Z-order guess is made when a target is unknown.
- Toolbar buttons and color swatches are non-focusable, reducing focus churn after mouse clicks.
- `OverlayDrawingController` renders the first freehand preview immediately on mouse down instead of waiting for pointer movement.
- `WpfDrawingElementRenderer` renders one-point freehand strokes as visible round dots, so a single click creates a mark.

## Post-Release Mouse Wheel Thickness Refinement

The latest toolbar/input refinement makes pen thickness adjustable from the mouse wheel:

- `IOverlayDrawingController.AdjustDrawingThicknessByWheelDelta` centralizes mouse-wheel thickness changes and clamps them to the validated 1-96 px drawing range.
- `OverlayDrawingController` subscribes and unsubscribes overlay `MouseWheel` events with the rest of the overlay input handlers, so wheel-up/wheel-down changes work directly over the transparent drawing surface.
- Active freehand and shape previews redraw immediately after a wheel thickness change, while eraser drags keep their fixed hit radius.
- `MainWindow.OnPreviewMouseWheel` routes wheel changes from the docked toolbar to `MainViewModel.AdjustThicknessFromMouseWheel`, and limits toolbar handling to the toolbar column when settings are expanded.

## Post-Release Eraser Shortcut Cursor And Icon Refinement

The latest eraser-focused refinement keeps shortcut, cursor, and release assets aligned:

- `AppSettings.CreateDefaultShortcuts` assigns `Alt+E` to `ToolIds.Eraser`, and `SettingsMigrationService` backfills missing default shortcuts into older settings files when the default gesture is not already claimed.
- `OverlayDrawingController` loads an embedded `Assets/Eraser.cur` resource for eraser mode instead of reusing the generic crosshair cursor; the cursor falls back to the crosshair if the resource cannot be loaded.
- The committed `ScreenMarker.ico` application icon remains the single source for the executable icon and development tray icon.

## Post-Release Professional Brand And Cursor System

The current visual asset system presents one consistent screen-annotation identity without changing drawing behavior:

- `ScreenMarkerIconMaster.png` is the checked-in source for a monitor, annotation stroke, and stylus mark that represents drawing directly over the screen without a bin, caddy, or generic utility-app silhouette.
- `scripts/generate-visual-assets.ps1` deterministically creates a nine-size `ScreenMarker.ico` for 16 through 256 px Windows surfaces and regenerates the native cursor set.
- `OverlayDrawingController` routes pen/notebook, eraser, line, arrow, and rectangle modes through embedded `.cur` resources with stock WPF cursor fallbacks.
- `ScreenMarker.Rendering.Wpf` embeds all cursor assets under `Assets/*.cur`, so cursor resources stay packaged with the rendering assembly.
- `Pen.cur`, `Eraser.cur`, `Line.cur`, `Arrow.cur`, and `Rectangle.cur` share dark visibility outlines, light separation edges, tool-specific accent colors, and explicit drawing-point markers.
- Every cursor contains native 32, 48, and 64 px entries with proportionally scaled hotspots for common 100%, 150%, and 200% Windows DPI settings.

## Post-Release Vibrant Theme And Cursor Correction

The latest visual refinement keeps the docked-toolbar architecture while improving the application polish:

- `MainWindow.xaml` defines multi-color shell, toolbar rail, accent ribbon, hover, and pressed-state brushes for a more vibrant control panel without changing toolbar dimensions.
- Toolbar tool glyphs use colorful pen, eraser, line, arrow, rectangle, undo/redo, and clear artwork while keeping the existing icon-only command surface.
- `SettingsPanel.xaml` applies matching dark vibrant tab, section, input, list, and button styling inside the embedded settings panel.
- `OverlayDrawingController` now uses the embedded `Pen.cur` for freehand and notebook cursor modes instead of the stock WPF pen cursor.
- `Arrow.cur` was regenerated as a cleaner diagonal drawing-arrow cursor with an explicit tail hotspot, replacing the previous crooked-looking arrow cursor.

## Drawing Model

The domain model will define immutable or effectively immutable finalized drawing elements:

- `FreehandStrokeElement`
- `LineElement`
- `ArrowElement`
- `RectangleElement`

Each element will carry a stable identifier, geometry data, color, thickness, opacity, bounds, and creation metadata where useful. Rendering behavior stays outside domain storage.
Erased elements are removed through command history rather than mutating rendered WPF visuals directly.

Tool support should be registry-based so future tools can be added without scattering monolithic switches across the application.

## Rendering Approach

The initial renderer will use WPF retained-mode vector rendering:

- One transparent topmost overlay window per physical monitor.
- Per-Monitor V2 DPI awareness through the application manifest.
- Borderless, no-taskbar, no-activate overlay windows.
- Click-through while idle.
- Interactive pointer capture only while drawing.
- Frozen `StreamGeometry` or equivalent immutable optimized geometry for finalized elements.
- A separate active-preview visual redrawn in place during pointer movement, with long freehand previews split into retained chunks plus a short live tail.
- One-point freehand strokes rendered as dots.
- No continuous rendering loop while idle.

Direct2D interop is not part of the initial architecture. It can be reconsidered only if profiling shows WPF retained-mode rendering cannot meet the performance targets.

## Required Windows APIs

Expected platform APIs and concepts:

- WPF `Application`, `Window`, `HwndSource`, `DrawingVisual`, `VisualHost`, stylus and mouse input events.
- WPF DPI helpers such as `VisualTreeHelper.GetDpi`.
- Win32 monitor enumeration through `EnumDisplayMonitors` and `GetMonitorInfo`.
- DPI handling through Per-Monitor V2 manifest support, `WM_DPICHANGED`, and related DPI APIs where needed.
- Display-change handling through `WM_DISPLAYCHANGE` and/or `SystemEvents.DisplaySettingsChanged`.
- Window styles through `GetWindowLongPtr`, `SetWindowLongPtr`, `WS_EX_TRANSPARENT`, `WS_EX_LAYERED`, `WS_EX_TOOLWINDOW`, and `WS_EX_NOACTIVATE`.
- Global shortcuts through `RegisterHotKey`, `UnregisterHotKey`, and `WM_HOTKEY`.
- Scoped keyboard handling for Escape and shortcut recording only where `RegisterHotKey` is insufficient.
- Startup registration through the per-user `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` key, with correctly quoted paths.
- Single-instance coordination through a named mutex plus a narrow signal channel such as named pipes or `WM_COPYDATA`.
- Tray integration through `System.Windows.Forms.NotifyIcon`, disposed on shutdown.

## Technical Risks

- Transparent click-through overlays can easily steal focus or block normal input if window styles are wrong.
- Mixed-DPI and negative monitor coordinates require careful conversion between physical, device-independent, and virtual-screen coordinates.
- Global hotkeys can fail because Windows or another application owns a combination.
- Low-level keyboard handling must remain narrowly scoped to avoid privacy and reliability issues.
- Transparent WPF windows can have performance costs, especially across multiple monitors.
- UI automation cannot fully prove stylus, multi-monitor, sleep/resume, protected content, or exclusive-fullscreen behavior.
- Installer tooling was not found in PATH during Phase 0, so packaging must detect tooling and document prerequisites.
- Protected video, secure desktops, elevated applications, anti-cheat-protected games, and exclusive-fullscreen applications may restrict overlays. ScreenMarker must document this and must not attempt bypasses.
