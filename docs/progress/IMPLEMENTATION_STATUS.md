# Implementation Status

Date: 2026-06-27

Repository root: `C:\Users\LOQ\Documents\Codex\2026-06-27\files-mentioned-by-the-user-you\outputs\ScreenMarker`

## Phase 0 - Repository Discovery and Planning

Status: Complete.

### Beginning State

1. Current directory inspected:
   - `C:\Users\LOQ\Documents\Codex\2026-06-27\files-mentioned-by-the-user-you`
2. Git branch and status inspected:
   - Initial directory was not a Git repository.
   - No existing ScreenMarker repository was found under `C:\Users\LOQ\Documents\Codex`.
   - A new repository was initialized at `outputs\ScreenMarker` on branch `main`.
3. Existing files inspected:
   - The initial projectless workspace contained `outputs\` and `work\`.
4. Installed .NET SDK versions inspected:
   - `9.0.315`
   - `10.0.301`
5. Available Windows build environment inspected:
   - Windows 11 Pro, build `26200`, x64.
   - PowerShell `7.6.3`.
   - Git `2.48.1.1`.
   - .NET SDK `10.0.301`; MSBuild `18.6.4`.
   - .NET Windows Desktop runtime `10.0.9`.
   - Visual Studio Community 2022 `17.14.35`.
   - Managed Desktop workload installed.
   - Windows SDK include versions `10.0.22621.0` and `10.0.26100.0`.
   - `msbuild`, `nuget`, `iscc`, `makensis`, `candle`, `light`, and `wix` were not found in PATH, although Visual Studio MSBuild exists at `C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe`.

### Proposed Final Project Graph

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

No circular references are permitted.

### Key Windows APIs

- WPF `Application`, `Window`, `HwndSource`, `DrawingVisual`, `VisualHost`, mouse and stylus input.
- `EnumDisplayMonitors`, `GetMonitorInfo`, DPI APIs, `WM_DPICHANGED`, and `WM_DISPLAYCHANGE`.
- Extended window styles including `WS_EX_TRANSPARENT`, `WS_EX_LAYERED`, `WS_EX_TOOLWINDOW`, and `WS_EX_NOACTIVATE`.
- `RegisterHotKey`, `UnregisterHotKey`, and `WM_HOTKEY`.
- Narrow keyboard handling for Escape and shortcut recording only.
- `System.Windows.Forms.NotifyIcon` for tray integration.
- Per-user startup registration through `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- Named mutex plus a narrow signal channel for single-instance behavior.

### Major Technical Risks

- Transparent overlays can block input or steal focus if window styles are incorrect.
- Mixed DPI and negative monitor coordinates can cause pointer misalignment.
- Global hotkey registration can fail because combinations are reserved or owned by other apps.
- Keyboard handling must avoid becoming a broad logger.
- Transparent WPF rendering may need profiling with thousands of objects.
- Manual hardware scenarios such as stylus, sleep/resume, and multi-monitor DPI cannot be fully proven by unit tests.
- Installer command-line tooling was not available in PATH during Phase 0.

### Test Strategy

- Unit-test deterministic domain, settings, profile, hotkey, and geometry logic.
- Keep UI behavior covered by smoke tests plus the manual checklist.
- Add xUnit smoke tests in Phase 1.
- Expand automated coverage in each feature phase.
- Use manual release verification for tray, overlays, monitor changes, installer, and published executable behavior.

### Packaging Strategy

- Use .NET self-contained single-file `win-x64` portable publishing.
- Create reproducible PowerShell scripts under `scripts/`.
- Prefer a committed WiX-based installer definition with pinned tooling if available and suitable.
- Report missing installer prerequisites clearly.
- Do not fabricate code signing.

### Phase 1 Acceptance Criteria

1. `ScreenMarker.sln` exists.
2. `global.json` pins a stable .NET 10 SDK compatible with the inspected environment.
3. Shared build settings exist in `Directory.Build.props` or an equivalent central file.
4. `src/ScreenMarker.App` exists and contains a minimal WPF startup path.
5. `src/ScreenMarker.Core` exists.
6. `src/ScreenMarker.Infrastructure` exists.
7. `src/ScreenMarker.Rendering.Wpf` exists.
8. `tests/ScreenMarker.Core.Tests` exists.
9. `tests/ScreenMarker.Infrastructure.Tests` exists.
10. `tests/ScreenMarker.Rendering.Tests` exists.
11. Project references match the documented graph and contain no circular references.
12. Dependency-injection composition exists in the app project.
13. The empty WPF application launches without a startup exception.
14. xUnit smoke tests exist and pass.
15. `dotnet restore ScreenMarker.sln` succeeds.
16. `dotnet build ScreenMarker.sln -c Release --no-restore` succeeds with zero errors.
17. `dotnet test ScreenMarker.sln -c Release --no-build` succeeds.
18. This implementation-status file is updated with Phase 1 results.
19. Phase 1 is committed after checks pass.

### Files Created During Phase 0

- `.gitignore`
- `.gitattributes`
- `AGENTS.md`
- `README.md`
- `docs/ARCHITECTURE.md`
- `docs/DEVELOPMENT.md`
- `docs/TESTING.md`
- `docs/RELEASE.md`
- `docs/MANUAL_TEST_CHECKLIST.md`
- `docs/decisions/README.md`
- `docs/decisions/0001-use-dotnet-10-wpf.md`
- `docs/decisions/0002-retained-wpf-overlay.md`
- `docs/decisions/0003-settings-hotkeys-packaging.md`
- `docs/progress/IMPLEMENTATION_STATUS.md`

### Phase 0 Acceptance Criteria

- Repository and environment inspected.
- .NET 10 stable availability verified.
- Initial documentation created.
- `AGENTS.md` created.
- Initial architecture decisions created.
- Phase 1 acceptance criteria documented.
- No application implementation started.

### End-of-Phase Checks

Phase 0 has no solution or projects by design, so package restore, build, and automated test commands are not applicable until Phase 1 creates buildable artifacts.

Commands run during Phase 0 discovery:

- `Get-Location`
- `git status --short --branch`
- `Get-ChildItem -Force`
- `dotnet --list-sdks`
- `dotnet --info`
- `dotnet workload list`
- Visual Studio discovery through `vswhere`
- Windows SDK discovery through `Get-ChildItem`
- Tool discovery through `Get-Command`

Validation commands run before the Phase 0 commit:

- `rg --files`
- Required-file existence check with `Test-Path`
- `git diff --check`
- ASCII content check
- `git status --short --branch`

No source implementation, overlays, settings persistence, hotkeys, tray integration, packaging, or installer behavior exists yet.
