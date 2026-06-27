# 0001 - Use .NET 10 and WPF

Status: Accepted in Phase 0

Date: 2026-06-27

## Context

ScreenMarker needs a Windows desktop UI, transparent overlays, native-window interop, tray behavior, and access to stable Windows desktop APIs. The requested baseline is C#, .NET 10 stable, WPF, x64 Release builds, MVVM, dependency injection, and xUnit.

## Decision

Use .NET 10 stable and WPF for the initial implementation.

Production and test projects will target `net10.0-windows` unless a future phase records a narrow reason for a non-Windows target. `ScreenMarker.Core` must remain free of WPF references even when it targets Windows, preserving domain separation while satisfying the Windows desktop baseline.

Use MVVM for user-facing windows and dependency injection through `Microsoft.Extensions.DependencyInjection` or `Microsoft.Extensions.Hosting`.

## Consequences

- WPF provides mature transparent windows, retained vector rendering, input, stylus support, and Win32 interop.
- The application remains Windows-specific, which matches the product goal.
- Visual Studio and the .NET SDK can build the app without introducing WinUI 3 packaging complexity.
- Core domain code must be kept clean by review and project-reference boundaries, not by relying only on target-framework portability.
