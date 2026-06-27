using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ScreenMarker.Rendering.Wpf.Monitors;
using ScreenMarker.Rendering.Wpf.Native;
using ScreenMarker.Rendering.Wpf.Notebook;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Wpf.Overlay;

public sealed class OverlayWindow : Window
{
    private readonly IOverlayWindowNativeService _nativeService;
    private bool _hasSource;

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
        var contentRoot = new Grid
        {
            Background = Brushes.Transparent,
        };

        NotebookBackground = new NotebookBackgroundElement();
        VisualHost = new OverlayVisualHost();
        contentRoot.Children.Add(NotebookBackground);
        contentRoot.Children.Add(VisualHost);
        Content = contentRoot;
    }

    public DisplayMonitor Monitor { get; }

    public NotebookBackgroundElement NotebookBackground { get; }

    public OverlayVisualHost VisualHost { get; }

    public void SetNotebookMode(bool isEnabled, INotebookTheme? theme)
    {
        NotebookBackground.SetNotebook(isEnabled, theme);
    }

    public void SetInteractive(bool isInteractive)
    {
        Focusable = isInteractive;
        IsHitTestVisible = isInteractive;

        if (_hasSource)
        {
            if (isInteractive)
            {
                _nativeService.ApplyInteractiveOverlayStyles(this);
                if (IsVisible)
                {
                    Activate();
                    Focus();
                    Keyboard.Focus(this);
                }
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
        _hasSource = true;
        _nativeService.ApplyIdleOverlayStyles(this);
    }
}
