# Development

## Prerequisites

Phase 0 verified the following local environment:

- Windows 11 Pro, build `26200`, x64.
- PowerShell `7.6.3`.
- Git `2.48.1.1`.
- .NET SDK `10.0.301`.
- .NET Windows Desktop runtime `10.0.9`.
- Visual Studio Community 2022 `17.14.35`.
- Visual Studio Managed Desktop workload.
- Windows SDKs `10.0.22621.0` and `10.0.26100.0`.

No WiX, Inno Setup, or NSIS command-line installer tools were found in PATH during Phase 0 or Phase 12. Installer generation is still scripted and will run automatically when WiX v4 or later is installed.

## Phase Discipline

Development proceeds phase by phase. Before starting a phase, inspect the repository, summarize current state, list files to change, and state acceptance criteria. At the end of a phase, run the relevant restore, build, and test commands that apply to the artifacts that exist.

Phase 12 completed packaging and release automation. Future work should continue to update the phase/status documentation and release scripts when behavior changes.

## Planned Commands

Use:

```powershell
dotnet restore ScreenMarker.sln
dotnet build ScreenMarker.sln -c Release --no-restore
dotnet test ScreenMarker.sln -c Release --no-build
```

WPF startup smoke test:

```powershell
dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --smoke-test
```

Equivalent script entry points are maintained under `scripts/`:

```powershell
./scripts/restore.ps1
./scripts/build.ps1
./scripts/test.ps1
./scripts/run.ps1
./scripts/publish-portable.ps1
./scripts/package-installer.ps1
./scripts/verify-release.ps1
./scripts/generate-visual-assets.ps1
```

`generate-visual-assets.ps1` uses the committed `ScreenMarkerIconMaster.png` source to recreate the multi-size executable icon and generates the five multi-resolution Windows cursor resources. Run the related release-layout and rendering tests after changing the source or generator.

To create the portable release:

```powershell
./scripts/publish-portable.ps1
```

To verify the release end to end:

```powershell
./scripts/verify-release.ps1
```

The verifier restores, builds, tests, publishes, checks metadata, launches the published executable with `--smoke-test`, and records `artifacts/logs/release-verification.json`.

## Coding Standards

- C# with nullable reference types enabled.
- Implicit usings enabled where appropriate.
- Important warnings treated as errors.
- Package versions pinned.
- MVVM for UI structure.
- Dependency injection through `Microsoft.Extensions.DependencyInjection` or `Microsoft.Extensions.Hosting`.
- `System.Text.Json` for JSON.
- xUnit for non-UI automated tests.
- No circular project references.
- No broad keyboard logging.
- No network communication or telemetry in the initial release.

## Phase 1 Acceptance Criteria

Phase 1 was accepted on 2026-06-27 when:

1. `ScreenMarker.sln` exists.
2. `global.json` pins a stable .NET 10 SDK compatible with the inspected environment.
3. Shared build settings exist in `Directory.Build.props` or an equivalent central file.
4. Production projects exist under `src/`:
   - `ScreenMarker.App`
   - `ScreenMarker.Core`
   - `ScreenMarker.Infrastructure`
   - `ScreenMarker.Rendering.Wpf`
5. Test projects exist under `tests/`:
   - `ScreenMarker.Core.Tests`
   - `ScreenMarker.Infrastructure.Tests`
   - `ScreenMarker.Rendering.Tests`
6. Project references match the documented graph and contain no circular references.
7. The WPF application has a minimal startup path and dependency-injection composition root.
8. The empty application can launch without throwing a startup exception.
9. xUnit smoke tests exist and pass.
10. `dotnet restore ScreenMarker.sln` succeeds.
11. `dotnet build ScreenMarker.sln -c Release --no-restore` succeeds with zero errors and zero warnings.
12. `dotnet test ScreenMarker.sln -c Release --no-build` succeeds.
13. `dotnet run --project src/ScreenMarker.App/ScreenMarker.App.csproj -c Release --no-build -- --smoke-test` exits with code 0.
14. `docs/progress/IMPLEMENTATION_STATUS.md` is updated with Phase 1 results.
15. The Phase 1 changes are committed after checks pass.
