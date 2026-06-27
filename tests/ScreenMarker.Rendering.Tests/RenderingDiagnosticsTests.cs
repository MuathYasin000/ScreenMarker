using ScreenMarker.Rendering.Wpf.Diagnostics;

namespace ScreenMarker.Rendering.Tests;

public sealed class RenderingDiagnosticsTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    public void FromWpfTierValue_MapsSupportedTiers(int tier, bool usesHardwareAcceleration)
    {
        var diagnostics = RenderingDiagnostics.FromWpfTierValue(tier);

        Assert.Equal(tier, diagnostics.Tier);
        Assert.Equal(usesHardwareAcceleration, diagnostics.UsesHardwareAcceleration);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void FromWpfTierValue_RejectsUnsupportedTiers(int tier)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderingDiagnostics.FromWpfTierValue(tier));
    }
}
