# 0002 - Use Retained WPF Overlay Rendering

Status: Accepted in Phase 0

Date: 2026-06-27

## Context

ScreenMarker must draw over normal Windows applications with near-zero idle CPU usage, support multiple monitors and DPI scales, and keep completed annotations visible without rebuilding the entire scene on every pointer move.

## Decision

Use one transparent WPF overlay window per physical monitor, coordinated by a rendering service. Use a retained vector model based on `DrawingVisual`, frozen geometries, and a dedicated active-preview visual.

The overlay will be click-through while idle and become interactive only while drawing. Per-Monitor V2 DPI awareness will be declared in the app manifest and DPI/display changes will be handled explicitly.

Do not introduce Direct2D interop in the initial release. Reconsider only if profiling demonstrates WPF retained rendering cannot meet the stated performance targets.

## Consequences

- Retained visuals avoid full-scene reconstruction on every pointer move.
- One window per monitor simplifies negative coordinates, mixed DPI, and display changes.
- Transparent topmost WPF windows need careful Win32 style management and manual testing.
- Rendering performance must be measured with large annotation counts before release.
