# ScreenMarker Agent Guide

ScreenMarker is being built as a phased Windows 11 desktop application. Treat this repository as production code, even when the current phase contains only planning artifacts.

## Current Gate

Phase 11 is the active completed phase after this commit. Do not begin Phase 12 unless the user explicitly instructs you to do so.

Phase 12 is allowed to add packaging and release work: application icon, version metadata, publish scripts, portable executable generation, installer definition/generation where tooling is available, release verification, clean-clone build verification guidance, and release documentation. It must not introduce unrelated feature work beyond packaging/release acceptance criteria.

## Required Workflow

At the beginning of every phase:

1. Inspect the current working directory.
2. Inspect Git branch and status.
3. Inspect relevant files.
4. Verify .NET SDK availability.
5. Summarize current state.
6. List the exact files to change.
7. State acceptance criteria.

At the end of every phase:

1. Restore packages when a solution or project exists.
2. Build the complete solution when a solution exists.
3. Run all relevant automated tests when tests exist.
4. Report warnings and failures honestly.
5. Update `docs/progress/IMPLEMENTATION_STATUS.md`.
6. Commit only when required checks pass or when the phase has no buildable artifacts by design.

Never claim a command was run unless it was actually run. Never suppress compiler warnings just to make a build look clean.

## Engineering Rules

- Use C#, .NET 10 stable, WPF, MVVM, and xUnit.
- Keep nullable reference types enabled.
- Pin package versions in project files or central package management.
- Keep `ScreenMarker.Core` independent of WPF types even if the target framework is Windows-specific.
- Avoid circular project references.
- Prefer Win32 and WPF platform APIs over unnecessary dependencies.
- Encapsulate native APIs behind focused services.
- Dispose and unregister native resources, hooks, hotkeys, timers, windows, and event subscriptions.
- Do not add broad keyboard logging.
- Do not bypass Windows protected content, secure desktops, anti-cheat systems, elevated windows, or exclusive-fullscreen restrictions.
- Do not require administrator privileges for normal operation.

## Documentation Expectations

Keep these files current as implementation progresses:

- `README.md`
- `docs/ARCHITECTURE.md`
- `docs/DEVELOPMENT.md`
- `docs/TESTING.md`
- `docs/RELEASE.md`
- `docs/MANUAL_TEST_CHECKLIST.md`
- `docs/progress/IMPLEMENTATION_STATUS.md`
- `docs/decisions/*.md`
