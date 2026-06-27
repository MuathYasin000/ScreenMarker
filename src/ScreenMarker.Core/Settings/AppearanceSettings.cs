using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.Settings;

public sealed record AppearanceSettings
{
    public AppearanceMode Mode { get; init; } = AppearanceMode.System;

    public ColorRgba PenColor { get; init; } = ColorRgba.Red;

    public double PenThickness { get; init; } = 4;

    public double PenOpacity { get; init; } = 1;

    public string NotebookThemeId { get; init; } = "ruled";
}
