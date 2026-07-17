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

## Lifecycle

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

## Toolbar

- [ ] Side toolbar docks to the right edge of the primary screen.
- [ ] Toolbar and expanded settings panel use the vibrant themed background and colorful tool icons.
- [ ] Toolbar shows every tool and color without scrolling.
- [ ] Toolbar-only mode is a narrow aligned panel with no blank expanded settings region.
- [ ] Toolbar hide button removes the panel from the screen and leaves the app available from the notification area.
- [ ] Toolbar remains clickable while an overlay drawing tool or notebook mode is active.
- [ ] Tool icons activate the expected drawing modes.
- [ ] Eraser icon activates eraser mode.
- [ ] Undo and redo icons render as centered mirrored curved arrows.
- [ ] Color swatches update the active drawing color.
- [ ] Four pen-thickness buttons update the active drawing thickness and their icons visibly match their thickness.
- [ ] Mouse wheel up increases pen thickness and mouse wheel down decreases pen thickness from the toolbar and active overlay.
- [ ] Number keys `1` through `9` update the active drawing color while drawing.
- [ ] Number keys update color on the first press after using toolbar buttons.

## Drawing Tools

- [ ] Freehand pen draws smoothly with mouse.
- [ ] A single pen click creates a visible dot without needing pointer movement.
- [ ] Freehand pen draws with stylus where available.
- [ ] Line tool previews and finalizes.
- [ ] Arrow tool previews and finalizes.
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
- [ ] `Alt+D` selects Pen while another application is foregrounded.
- [ ] `Alt+E` selects Eraser while another application is foregrounded.
- [ ] `Alt+C` clears drawings while another application is foregrounded.
- [ ] `Alt+C` clears on the first press after drawing, erasing, or using the toolbar.
- [ ] Shortcut changes apply without restart.
- [ ] Internal shortcut conflicts are rejected.
- [ ] External registration failures are reported clearly without disabling shortcuts that registered successfully.
- [ ] Escape works on its first key-down while overlay drawing is active.
- [ ] Pressing `Alt+C` and then Escape immediately, including before releasing Alt, exits drawing mode without a second press or delay.
- [ ] Pressing Escape while Alt is still held does not invoke Windows `Alt+Esc`, cycle to another application, or move the previous application in Z-order.
- [ ] After activating a tool from another application and exiting with Escape, that application receives keyboard input immediately without an intervening mouse click.
- [ ] Selecting Pen from the collapsed toolbar does not activate the toolbar; after Escape, keyboard input returns to the exact application used before the toolbar click.
- [ ] Escape closes expanded settings and exits drawing/notebook mode in one press.
- [ ] Unrelated keyboard input is not swallowed.

## Settings

- [ ] Settings persist after restart.
- [ ] Settings opens as an expanded area of the docked toolbar, not a separate window.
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
- [ ] Left-click restores the control window.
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
