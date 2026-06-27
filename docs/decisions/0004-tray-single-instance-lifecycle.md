# 0004 - Tray, Startup, and Single-Instance Lifecycle

Status: Accepted in Phase 9

Date: 2026-06-27

## Context

ScreenMarker must run from the notification area, avoid duplicate tray icons and global shortcut registrations, support launch-minimized behavior, and optionally start with Windows without requiring administrator privileges.

## Decision

Use `System.Windows.Forms.NotifyIcon` from the WPF application for notification-area integration. Keep the tray service in `ScreenMarker.App` because it directly coordinates WPF windows, drawing commands, and process shutdown.

Use a named mutex to determine single-instance ownership and a named pipe as the narrow activation signal channel. A second instance sends an activation message to the first instance and exits.

Use the per-user `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` key for start-with-Windows registration. Store a quoted executable path plus `--minimized` so Windows startup launches into the tray. Encapsulate registry access behind `IStartupRegistry` and keep command construction and stale-path detection testable without writing to the real registry.

Configure high DPI through the `ApplicationHighDpiMode` project property because enabling Windows Forms integration requires DPI settings to move out of the manifest.

## Consequences

- Normal operation does not require administrator privileges.
- The app owns exactly one tray icon per process and disposes it during shutdown.
- Duplicate launches do not create duplicate tray icons, hotkeys, or overlay windows.
- Startup registration is deterministic and can detect stale executable paths after relocation.
- The current Phase 9 tray Settings item restores the existing control window; the full settings window remains scheduled for Phase 10.
