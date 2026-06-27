using ScreenMarker.Core.Drawing;
using ScreenMarker.Rendering.Wpf.Monitors;

namespace ScreenMarker.Rendering.Tests;

public sealed class DisplayMonitorTests
{
    [Fact]
    public void BoundsDeviceIndependent_UsesMonitorDpiScale()
    {
        var monitor = new DisplayMonitor(
            @"\\.\DISPLAY1",
            new CanvasRect(-1920, 0, 1920, 1080),
            new CanvasRect(-1920, 0, 1920, 1040),
            DpiScaleX: 1.5,
            DpiScaleY: 2,
            IsPrimary: false);

        var bounds = monitor.BoundsDeviceIndependent;

        Assert.Equal(-1280, bounds.X);
        Assert.Equal(0, bounds.Y);
        Assert.Equal(1280, bounds.Width);
        Assert.Equal(540, bounds.Height);
    }
}
