using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Rendering.Wpf.Monitors;

public sealed record DisplayMonitor(
    string DeviceName,
    CanvasRect BoundsPixels,
    CanvasRect WorkAreaPixels,
    double DpiScaleX,
    double DpiScaleY,
    bool IsPrimary)
{
    public CanvasRect BoundsDeviceIndependent => new(
        BoundsPixels.X / DpiScaleX,
        BoundsPixels.Y / DpiScaleY,
        BoundsPixels.Width / DpiScaleX,
        BoundsPixels.Height / DpiScaleY);
}
