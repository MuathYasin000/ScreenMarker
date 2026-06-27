# 0005 - Release Automation and WiX Installer Definition

Status: Accepted in Phase 12

Date: 2026-06-27

## Context

ScreenMarker needs reproducible release commands, a portable self-contained Windows executable, version metadata, an application icon, and an installer path that does not require downloading opaque tools during the build.

The local environment has the .NET SDK but does not have WiX, Inno Setup, or NSIS command-line tooling in PATH.

## Decision

Use PowerShell scripts under `scripts/` as the release automation entry points for restore, build, test, run, portable publish, installer packaging, and release verification.

Use .NET publish for the portable `win-x64` self-contained single-file executable.

Use a committed WiX v4 source file under `installer/` for installer generation. The installer script builds an MSI when the `wix` command is available. When WiX is not available, it writes a prerequisite report under `artifacts/installer/` and exits successfully unless explicitly asked to require installer tooling.

## Consequences

- A clean clone can restore, build, test, publish, and smoke-test the portable executable with only the .NET SDK and PowerShell.
- Installer generation is reproducible on machines with WiX v4 or later.
- The repository does not download or vendor installer tooling without explicit user action.
- Local release verification can pass while clearly reporting that installer generation was skipped because WiX is absent.
