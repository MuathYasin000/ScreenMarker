# 0003 - Settings, Hotkeys, and Packaging Foundations

Status: Accepted in Phase 0

Date: 2026-06-27

## Context

ScreenMarker needs automatic settings persistence, global shortcuts, import/export profiles, portable publishing, and an installer. It must avoid administrator requirements, telemetry, broad keyboard logging, and unsafe deserialization.

## Decision

Use `System.Text.Json` for settings and profile files. Persist per-user settings under the appropriate application-data directory using atomic writes, validation, backup/recovery, and schema migrations.

Use `RegisterHotKey` and `UnregisterHotKey` for normal global shortcuts. Use narrowly scoped keyboard handling only for shortcut recording and Escape handling when the overlay is active.

Use a self-contained `win-x64` single-file portable publish for the portable release. Prefer a committed installer definition based on a stable, pinned WiX Toolset path if available and suitable. Do not download opaque executable installer tooling without permission.

## Consequences

- Settings remain human-readable and safe to validate.
- Hotkey conflicts can be detected and reported without intercepting unrelated keyboard input.
- Portable publishing is reproducible through the .NET SDK.
- Installer generation depends on available or explicitly approved tooling and must report missing prerequisites clearly.
