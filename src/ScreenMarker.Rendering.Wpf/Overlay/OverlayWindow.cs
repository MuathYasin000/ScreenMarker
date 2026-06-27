using System.Windows;
using System.Windows.Media;
using ScreenMarker.Rendering.Wpf.Monitors;
using ScreenMarker.Rendering.Wpf.Native;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Wpf.Overlay;

public sealed class OverlayWindow : Window
{
    private readonly IOverlayWindowNativeService _nativeService;

    public OverlayWindow(DisplayMonitor monitor, IOverlayWindowNativeService nativeService)
    {
        Monitor = monitor ?? throw new ArgumentNullException(nameof(monitor));
        _nativeService = nativeService ?? throw new ArgumentNullException(nameof(nativeService));

        var bounds = Monitor.BoundsDeviceIndependent;
        Left = bounds.X;
        Top = bounds.Y;
        Width = bounds.Width;
        Height = bounds.Height;

        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowActivated = false;
        ShowInTaskbar = false;
        Topmost = true;
        WindowStyle = WindowStyle.None;
        Focusable = false;
        IsHitTestVisible = false;
        Title = "ScreenMarker Overlay";
        VisualHost = new OverlayVisualHost();
        Content = VisualHost;
    }

    public DisplayMonitor Monitor { get; }

    public OverlayVisualHost VisualHost { get; }

    public void SetInteractive(bool isInteractive)
    {
        Focusable = isInteractive;
        IsHitTestVisible = isInteractive;

        if (IsInitialized)
        {
            if (isInteractive)
            {
                _nativeService.ApplyInteractiveOverlayStyles(this);
            }
            else
            {
                _nativeService.ApplyIdleOverlayStyles(this);
            }
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _nativeService.ApplyIdleOverlayStyles(this);
    }
}
