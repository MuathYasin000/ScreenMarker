namespace ScreenMarker.Core.Settings;

public sealed record RenderingSettings
{
    public RenderingQuality Quality { get; init; } = RenderingQuality.Balanced;

    public bool PreferHardwareAcceleration { get; init; } = true;

    public int ActiveFrameRateLimit { get; init; } = 144;

    public bool DiagnosticsEnabled { get; init; }
}
