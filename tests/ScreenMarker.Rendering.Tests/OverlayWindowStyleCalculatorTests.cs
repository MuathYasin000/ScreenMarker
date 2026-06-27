using ScreenMarker.Rendering.Wpf.Native;

namespace ScreenMarker.Rendering.Tests;

public sealed class OverlayWindowStyleCalculatorTests
{
    [Fact]
    public void AddIdleOverlayStyles_AddsRequiredExtendedStyles()
    {
        var styles = OverlayWindowStyleCalculator.AddIdleOverlayStyles(OverlayWindowStyles.None);

        Assert.True(styles.HasFlag(OverlayWindowStyles.Transparent));
        Assert.True(styles.HasFlag(OverlayWindowStyles.Layered));
        Assert.True(styles.HasFlag(OverlayWindowStyles.ToolWindow));
        Assert.True(styles.HasFlag(OverlayWindowStyles.NoActivate));
    }

    [Fact]
    public void AddInteractiveOverlayStyles_RemovesClickThroughAndNoActivate()
    {
        var styles = OverlayWindowStyleCalculator.AddIdleOverlayStyles(OverlayWindowStyles.None);

        var interactive = OverlayWindowStyleCalculator.AddInteractiveOverlayStyles(styles);

        Assert.False(interactive.HasFlag(OverlayWindowStyles.Transparent));
        Assert.True(interactive.HasFlag(OverlayWindowStyles.Layered));
        Assert.True(interactive.HasFlag(OverlayWindowStyles.ToolWindow));
        Assert.False(interactive.HasFlag(OverlayWindowStyles.NoActivate));
    }
}
