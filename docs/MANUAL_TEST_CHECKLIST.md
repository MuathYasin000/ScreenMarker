# Manual Test Checklist

Use this checklist once the corresponding features exist. Record environment details, app version, commit, monitor layout, DPI settings, and results for every release candidate.

## Environment

- [ ] Windows 11 supported build.
- [ ] Single monitor.
- [ ] Two or more monitors.
- [ ] Mixed DPI monitors.
- [ ] Monitor with negative virtual-screen coordinates.
- [ ] Monitor arranged above or left of primary.
- [ ] Mouse input.
- [ ] Stylus input where hardware is available.

## Interactive navigation regression

Run this from the repository root in an unlocked Windows desktop session. The checker uses a synthetic foreground window and isolated settings. Keep the mouse and keyboard still while it runs.

```powershell
dotnet run --project tests/ScreenMarker.ToolbarCheck/ScreenMarker.ToolbarCheck.csproj -c Release
```

- [ ] Tap Left Alt briefly and verify the wheel stays hidden. Hold it and verify the wheel opens at the pointer. Release it and verify the wheel disappears.
- [ ] A native mouse click changes a quick color while `GetForegroundWindow` continues to return the fixture. The foreground event hook reports any transient wheel activation.
- [ ] Open and close Settings three times. Verify the center button expands Settings without opening a second WPF window, the view stays open after Alt release, and closing restores the fixture foreground.
- [ ] Run at Windows scales of 100%, 125%, 150%, and 200% on one display. The checker prints the native HWND DPI. Verify all wheel controls fit near every screen edge, and scroll each Settings tab when the desktop work area is short.
- [ ] Repeat with Windows Transparency effects off, Animation effects off, and a contrast theme. Check solid palette fallbacks, focus and readability. Repeat the solid fallback on a Windows build without the supported Acrylic backdrop.
- [ ] Add `-- --capture <directory>` to capture the wheel and Settings over the checker backdrop, or `-- --shell-capture <directory>` for the tray menu and native-caption notice.
- [ ] Add `-- --drawing` and verify the first pen mark appears promptly, the continuous stroke finalizes, a one-pixel-step stroke keeps its turn, and the fixture regains focus when drawing ends.
- [ ] Add `-- --motion` to check all six tool targets from the Settings hub to the rim, select Rectangle from the gap next to Settings, and check that shortcut feedback stays click-through. Add a directory after `--motion` to save two screenshots.

## Multi-monitor and mixed-DPI manual checks

- [ ] With two or more displays, hold Left Alt over each display. Verify the wheel stays inside that display's work area, including near screen edges. Repeat after changing the primary display.
- [ ] Put a secondary display above or left of the primary and configure a different DPI scale on each. Verify pointer alignment, native cursor sizes and hotspots, and drawing input on every display.
- [ ] While drawing across monitors, verify overlay capture leaves the underlying apps unblurred. Escape returns keyboard input to the previous foreground application.
- [ ] Disconnect and reconnect a monitor, then repeat after sleep and resume. Check overlay coverage, wheel placement, shortcuts, and focus restoration.

## Lifecycle

- [ ] Launch with a fresh profile. The three-page guide introduces the wheel, shortcuts, tray, and isolated practice ink. Check Next, Back, Done, Skip, and Windows native close.
- [ ] Launch a second time after closing the guide. Confirm that it skips the guide and that Settings → General → Getting started reopens it.
- [ ] Add `-- --onboarding` to the interactive checker to verify completion in an isolated profile. Pass a directory after the option to save screenshots.
- [ ] Append `--light` or `--dark` after a checker option to preview an app theme without changing Windows preferences. Verify the native title bars and the compact guide layout.

- [ ] First launch succeeds.
- [ ] Repeated launch and exit does not leave duplicate tray icons.
- [ ] Second instance signals existing instance.
- [ ] Fatal startup errors are logged in a discoverable location.
- [ ] Diagnostics logging creates a readable log only when enabled.
- [ ] Sleep/resume keeps overlays and shortcuts healthy.
- [ ] Monitor disconnect/reconnect is handled.

## Overlay

- [ ] Overlay appears on all active monitors.
- [ ] Idle overlay permits normal Windows interaction.
- [ ] Overlay does not steal focus while idle.
- [ ] Overlay aligns drawing with pointer position on every monitor.
- [ ] Selecting Pen, Line, Arrow, or Rectangle allows drawing directly over the desktop and normal apps without entering notebook mode.
- [ ] Active drawing overlay blocks accidental clicks into underlying applications while drawing.
- [ ] Video or animation underneath continues while drawing overlay receives input.
- [ ] Escape exits drawing and notebook mode and returns input to Windows.
- [ ] Mouse cursor changes to the professional custom Pen/notebook, Eraser, Line, Arrow, or Rectangle cursor and remains crisp at 100%, 150%, and 200% display scaling.
- [ ] Protected content and elevated windows are documented as restricted where applicable.

## Navigation wheel

- [ ] The wheel appears only during the Alt hold unless it was opened from the notification area.
- [ ] The tool segments, Settings center, all nine colors, four stroke widths, and four history and exit actions fit without scrolling.
- [ ] The wheel remains usable with the drawing input shield active. The gaps allow interaction with the surface behind it.
- [ ] Tools activate the expected modes, and the accent updates for the active tool.
- [ ] Palette clicks, number keys, and mouse-wheel thickness changes apply to the active drawing style.
- [ ] Pressing an existing Alt shortcut while the wheel is open dismisses the wheel and invokes its normal action.
- [ ] Hold Left Alt and sweep across the tools as the wheel opens. Verify that the artwork fans out while the targets stay fixed. Move from the Settings hub to the rim and across the seams between wedges. Check that the closest tool highlights throughout the arc and that space outside the arc stays click-through.
- [ ] Select a drawing tool and start a stroke immediately. The wheel disappears on selection so its animation cannot overlap the start of the stroke.

## Drawing Tools

- [ ] Freehand pen draws smoothly with mouse.
- [ ] A single pen click creates a visible dot without needing pointer movement.
- [ ] Freehand pen draws with stylus where available.
- [ ] Line tool previews and finalizes.
- [ ] Arrow tool previews and finalizes.
- [ ] An arrow stroke starts at the upper-right tip of its cursor. Check alignment at each supported DPI scale.
- [ ] Rectangle tool previews and finalizes when dragged in every direction.
- [ ] Eraser removes touched pen, line, arrow, and rectangle annotations.
- [ ] Tool switching through shortcuts is responsive.
- [ ] Canceled previews do not enter history.

## Notebook Mode

- [ ] Notebook mode covers selected monitors with opaque paper.
- [ ] Blue rules, red margin, and subtle texture render correctly.
- [ ] All current drawing tools work in notebook mode.
- [ ] Escape exits notebook mode reliably after entering through `Alt+V`.

## Undo, Redo, Clear

- [ ] Each completed freehand stroke is one undoable action.
- [ ] Each line is one undoable action.
- [ ] Each arrow is one undoable action.
- [ ] Each rectangle is one undoable action.
- [ ] One eraser drag is one undoable action.
- [ ] Redo restores the most recently undone action.
- [ ] A new action after undo clears redo.
- [ ] Clear removes drawings immediately.
- [ ] Clear can be undone.

## Shortcuts

- [ ] Default shortcuts register.
- [ ] Load or import a legacy profile that assigned Alt+G. That action becomes unassigned while its other bindings remain available.
- [ ] `Alt+D` selects Pen while another application is foregrounded.
- [ ] `Alt+E` selects Eraser while another application is foregrounded.
- [ ] `Alt+C` clears drawings while another application is foregrounded.
- [ ] `Alt+C` clears on the first press after drawing, erasing, or using the wheel.
- [ ] Shortcut changes apply without restart.
- [ ] Press drawing shortcuts and number keys while drawing. Verify that the badge shows the action or color and its shortcut, updates on successive presses, and disappears on its own. With Windows animation effects off, verify that the badge appears and disappears without motion.
- [ ] Internal shortcut conflicts are rejected.
- [ ] External registration failures are reported clearly without disabling shortcuts that registered successfully.
- [ ] Escape works on its first key-down while overlay drawing is active.
- [ ] Pressing `Alt+C` and then Escape immediately, including before releasing Alt, exits drawing mode without a second press or delay.
- [ ] Pressing Escape while Alt is still held does not invoke Windows `Alt+Esc`, cycle to another application, or move the previous application in Z-order.
- [ ] After activating a tool from another application and exiting with Escape, that application receives keyboard input immediately without an intervening mouse click.
- [ ] Selecting Pen from the wheel does not activate the wheel; after Escape, keyboard input returns to the exact application used before the wheel click.
- [ ] Escape closes expanded settings and exits drawing/notebook mode in one press.
- [ ] Unrelated keyboard input is not swallowed.

## Settings

- [ ] Settings persist after restart.
- [ ] Settings expands from the center of the wheel inside the same window.
- [ ] Escape closes the expanded settings panel before exiting drawing mode.
- [ ] General settings update startup, launch-minimized, and tray behavior.
- [ ] Appearance settings update pen color, thickness, opacity, and notebook theme.
- [ ] Drawing settings update smoothing and history limit.
- [ ] Keyboard shortcut recording supports confirm and cancel.
- [ ] Shortcut restore defaults works for one action and all actions.
- [ ] Shortcut import/export works with human-readable JSON.
- [ ] Malformed settings recover from backup or defaults.
- [ ] Import rejects invalid profiles without overwriting active settings.
- [ ] Export creates human-readable JSON.
- [ ] Start-with-Windows enables and disables reliably.
- [ ] Reset settings is clear and reversible where appropriate.

## Tray

- [ ] Tray icon appears exactly once.
- [ ] Tray icon uses the professional display, annotation-stroke, and stylus ScreenMarker app icon.
- [ ] Left-click opens the wheel.
- [ ] Double-click resumes freehand drawing.
- [ ] Resume Drawing works from the context menu.
- [ ] Settings opens the settings/control window.
- [ ] Clear Drawings works.
- [ ] Exit shuts down cleanly.
- [ ] Minimize-to-tray and launch-minimized settings behave as documented.

## Packaging

- [ ] Release build succeeds.
- [ ] Automated tests pass.
- [ ] Portable publish succeeds.
- [ ] Published executable uses the professional display, annotation-stroke, and stylus ScreenMarker app icon.
- [ ] Published executable launches without relying on development output.
- [ ] Release verification script succeeds.
- [ ] Installer generation succeeds where WiX tooling is available.
- [ ] Installer script reports a clear prerequisite when WiX is unavailable.
- [ ] Installer installs per-user by default.
- [ ] Uninstall works.
- [ ] Upgrade works.
- [ ] User settings preservation/removal choice works.

## Stability

- [ ] Long-session drawing remains responsive.
- [ ] Freehand preview remains smooth after many finalized strokes.
- [ ] Long freehand drags remain smooth and do not visibly stutter as preview points accumulate.
- [ ] A single continuous pen stroke remains responsive after several hundred preview points.
- [ ] Finalizing new strokes remains responsive after thousands of existing annotations.
- [ ] CPU approaches zero when idle.
- [ ] Memory remains bounded with configured history limits.
- [ ] Large scenes with at least 5,000 simple objects remain responsive.
- [ ] No leaked hotkeys after exit.
- [ ] No leaked overlay windows after exit.
