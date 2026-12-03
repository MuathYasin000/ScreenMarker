using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ScreenMarker.Core.Application;
using ScreenMarker.Rendering.Wpf.Monitors;
using ScreenMarker.Rendering.Wpf.Native;
using ScreenMarker.Rendering.Wpf.Notebook;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Wpf.Overlay;

public sealed class OverlayWindow : Window
{
    private static readonly Brush IdleInputBrush = Brushes.Transparent;
    private static readonly Brush ActiveInputBrush = CreateActiveInputBrush();

    private readonly IOverlayWindowNativeService _nativeService;
    private readonly Grid _contentRoot;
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
        Title = $"{ScreenMarkerIdentity.DisplayName} Overlay";
        _contentRoot = new Grid
        {
            Background = IdleInputBrush,
        };

        NotebookBackground = new NotebookBackgroundElement();
        VisualHost = new OverlayVisualHost();
        _contentRoot.Children.Add(NotebookBackground);
        _contentRoot.Children.Add(VisualHost);
        Content = _contentRoot;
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
        _contentRoot.Background = isInteractive ? ActiveInputBrush : IdleInputBrush;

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

    private static Brush CreateActiveInputBrush()
    {
        var brush = new SolidColorBrush(Color.FromArgb(1, 0, 0, 0));
        brush.Freeze();
        return brush;
    }
}
