namespace ScreenMarker.Core.Settings;

public sealed record DrawingSettings
{
    public bool SmoothingEnabled { get; init; } = true;

    public double SmoothingStrength { get; init; } = 0.35;

    public double MinimumPointDistance { get; init; } = 1.5;
}
