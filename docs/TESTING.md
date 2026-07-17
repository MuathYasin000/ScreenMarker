# Testing

## Strategy

Automated tests will focus on deterministic non-UI behavior. WPF windowing, tray behavior, multi-monitor alignment, stylus input, and installer behavior will be covered by smoke tests and the manual checklist.

## Automated Test Areas

Core tests:

- Command history execute, undo, redo.
- Redo invalidation after new actions.
- Bounded history trimming.
- Clear undo behavior.
- Rectangle normalization.
- Line bounds.
- Arrowhead geometry, including horizontal, vertical, diagonal, reversed, and very short arrows.
- Freehand smoothing determinism.
- Point filtering and minimum-distance sampling.
- Hotkey value equality and parsing.
- Internal shortcut conflict detection.

Infrastructure tests:

- Settings defaults.
- Settings validation.
- JSON serialization round-trip.
- Malformed settings recovery.
- Settings migration.
- Profile export.
- Profile import validation.
- Unknown future action handling.

Rendering tests:

- Pure geometry conversion logic that does not require live WPF windows.
- Bounds and DPI-independent geometry calculations.
- Arrowhead and rectangle rendering data generation.
- Retained drawing diagnostics, including large finalized drawing states.

## Manual Test Coverage

The manual checklist in `docs/MANUAL_TEST_CHECKLIST.md` covers Windows 11 lifecycle, tray behavior, one and multiple monitors, mixed DPI, negative coordinates, display reconnect, sleep/resume, drawing tools, shortcuts, settings persistence, publishing, installer generation, and long-session stability.

## Phase 1 Test Status

Phase 1 includes xUnit smoke tests for:

- ScreenMarker product identity.
- Per-user data path composition.
- WPF rendering-tier diagnostic value validation.

The Phase 1 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 7 passed, 0 failed, 0 skipped.

## Phase 2 Test Status

Phase 2 adds tests for:

- Rectangle normalization and union.
- Drawing element immutability and bounds behavior.
- Hotkey parsing, formatting, equality, and duplicate detection.
- Settings defaults and validation.
- Settings serialization round-trip.
- Malformed settings recovery from backup.
- Schema migration normalization.
- Shortcut profile export/import, duplicate rejection, and unknown future action handling.

The Phase 2 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 21 passed, 0 failed, 0 skipped.

## Phase 3 Test Status

Phase 3 adds tests for:

- Execute adds one element as one undoable action.
- Undo removes exactly the most recent action.
- Redo restores the most recently undone action.
- New action after undo clears redo.
- History limits trim old undo actions.
- Reducing the history limit trims existing history.
- Clear removes drawings and can be undone.

The Phase 3 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 28 passed, 0 failed, 0 skipped.

## Phase 4 Test Status

Phase 4 adds tests for:

- DPI conversion from physical monitor bounds to device-independent bounds.
- Overlay extended-style composition for click-through/no-activate idle overlays.
- Removing click-through without removing layered/tool/no-activate styles.

The Phase 4 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 31 passed, 0 failed, 0 skipped.

The overlay smoke test also passed:

```powershell
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --overlay-smoke-test
```

## Phase 5 Test Status

Phase 5 adds tests for:

- Minimum-distance point filtering.
- Deterministic moving-average smoothing.
- Endpoint preservation during smoothing.

The Phase 5 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 33 passed, 0 failed, 0 skipped.

## Phase 6 Test Status

Phase 6 adds tests for:

- Horizontal arrowhead geometry.
- Vertical arrowhead geometry.
- Reversed arrowhead geometry.
- Diagonal arrowhead geometry.
- Extremely short arrow safeguards.

The Phase 6 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 38 passed, 0 failed, 0 skipped.

## Phase 7 Test Status

Phase 7 adds tests for:

- Internal shortcut duplicate rejection before native registration.
- External/native registration failure rollback.
- Escape being local-only while idle and temporarily registered in scoped plain/Alt variants only while the drawing input shield is active.
- `WM_HOTKEY` action dispatch.
- Virtual-key/modifier mapping.

The Phase 7 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 43 passed, 0 failed, 0 skipped.

## Phase 8 Test Status

Phase 8 adds tests for:

- Notebook theme lookup by id.
- Unknown notebook theme rejection.
- Duplicate notebook theme id rejection.
- Default ruled theme drawing on an STA WPF thread.

The Phase 8 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 47 passed, 0 failed, 0 skipped.

WPF startup smoke tests also passed:

```powershell
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --smoke-test
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --overlay-smoke-test
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --notebook-smoke-test
```

## Phase 9 Test Status

Phase 9 adds tests for:

- Quoted Windows startup command construction.
- Startup command executable parsing.
- Enabling the HKCU Run value through the startup registration service.
- Disabling the HKCU Run value through the startup registration service.
- Detecting current executable startup registrations.
- Detecting stale executable startup registrations.

The Phase 9 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 53 passed, 0 failed, 0 skipped.

The tray startup smoke test also passed:

```powershell
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --tray-smoke-test
```

## Phase 10 Test Status

Phase 10 adds tests for:

- RGB hex color parsing.
- ARGB hex color parsing.
- Invalid hex color rejection.

The Phase 10 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 58 passed, 0 failed, 0 skipped.

The settings-panel startup smoke test also passed:

```powershell
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --settings-smoke-test
```

## Phase 11 Test Status

Phase 11 adds tests for:

- Mixed retained drawing diagnostics element and point counts.
- A 5,000-object finalized drawing diagnostics path.
- Diagnostics log file creation and value sanitization.

The Phase 11 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 61 passed, 0 failed, 0 skipped.

## Phase 12 Test Status

Phase 12 adds tests for:

- Required release script existence.
- WiX installer definition existence.
- Application icon existence.
- App project release metadata.

The Phase 12 verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 63 passed, 0 failed, 0 skipped.

The release verification script also passed:

```powershell
./scripts/verify-release.ps1
```

Result: passed; portable executable smoke test succeeded; installer packaging was skipped with a WiX prerequisite report because `wix` was not installed.

## Post-Release Toolbar/Input Test Status

The toolbar/input refinement adds tests for:

- Number-row and numpad quick-color shortcut mapping.
- Palette color lookup.
- Interactive overlay style changes that remove click-through and no-activate while retaining layered/tool-window styles.
- Interactive overlay input-surface behavior that switches from fully transparent idle pixels to a 1-alpha drawing shield while active.
- Toolbar layout checks that prevent reintroducing a scroll viewer or collapsed on-screen tab.
- Tray icon checks that keep the ScreenMarker icon wired for development output and published executables.
- Embedded settings-panel layout checks that prevent the separate settings window/service from returning.
- Active preview visual replacement, so pointer movement does not rebuild all finalized retained visuals.
- Partial native-hotkey registration, so one OS-level shortcut conflict does not disable every registered shortcut.
- Thread-message-queue hotkey registration, so a null `RegisterHotKey` window handle remains a supported target.
- Toolbar layout checks that keep the toolbar at its bound width and keep the two-column tool/action groups in place.
- Large-scene visual batching checks that render 5,000 finalized elements into retained layers instead of thousands of WPF child visuals.
- Retained-layer reuse checks so appending new drawings preserves unchanged finalized layers.
- Toolbar quick-thickness layout checks that keep four stroke-width icon buttons wired to the active drawing style.
- Preview frame-rate wiring checks that keep the default at 144 FPS and apply the persisted rendering setting at startup and after settings saves.
- Stable active-preview checks that redraw preview content into the same retained visual without changing the visual child count on every frame.
- Chunked freehand-preview checks that keep retained preview chunks below the live tail and prevent the controller from returning to whole-stroke redraws on every pen frame.
- Eraser checks for geometry hit testing, undoable removal with order restoration, toolbar button wiring, and controller routing.
- Input-sensitivity checks for local shortcut fallback wiring, `MOD_NOREPEAT`, narrow Escape-hook suppression/repeat/cleanup behavior, drawing-shield state notifications, exact foreground-window capture/restoration without Z-order guessing, collapsed-toolbar no-activate styling, non-focusable toolbar buttons, immediate first freehand preview, and visible one-point pen dots.
- Mouse-wheel thickness checks for controller clamp behavior plus toolbar and overlay event routing.
- Eraser shortcut and cursor checks for the `Alt+E` default, safe settings migration, global hotkey registration, embedded cursor loading, and icon/cursor release asset layout.
- Visual asset checks for all nine screen-annotation app-icon sizes plus 32/48/64 px Pen, Eraser, Line, Arrow, and Rectangle cursor entries, scaled hotspots, embedded-resource loading, and PNG-backed native cursor payloads.
- Visual-theme checks that keep the toolbar and embedded settings panel on the vibrant themed resource set.

The verification run passed:

```powershell
dotnet test ScreenMarker.sln -c Release --no-build
```

Result: 107 passed, 0 failed, 0 skipped.
