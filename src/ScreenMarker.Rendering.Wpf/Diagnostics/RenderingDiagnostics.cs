namespace ScreenMarker.Rendering.Wpf.Diagnostics;

public sealed record RenderingDiagnostics(int Tier)
{
    public static RenderingDiagnostics FromWpfTierValue(int tier)
    {
        if (tier is < 0 or > 2)
        {
            throw new ArgumentOutOfRangeException(nameof(tier), tier, "WPF rendering tier must be between 0 and 2.");
        }

        return new RenderingDiagnostics(tier);
    }

    public bool UsesHardwareAcceleration => Tier > 0;
}
