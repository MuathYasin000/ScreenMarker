using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.History;
using ScreenMarker.Rendering.Wpf.Overlay;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Wpf.Input;

public sealed class OverlayDrawingController : IOverlayDrawingController
{
    private readonly IOverlayCoordinator _overlayCoordinator;
    private readonly WpfDrawingElementRenderer _renderer;
    private readonly FreehandStrokeProcessor _strokeProcessor = new();
    private readonly HashSet<OverlayWindow> _attachedWindows = [];
    private readonly List<CanvasPoint> _activePoints = [];
    private readonly CommandHistory _history = new(maximumUndoActions: 200);
    private OverlayWindow? _activeWindow;

    public OverlayDrawingController(IOverlayCoordinator overlayCoordinator, WpfDrawingElementRenderer renderer)
    {
        _overlayCoordinator = overlayCoordinator;
        _renderer = renderer;
    }

    public DrawingCanvasState CurrentState => _history.CurrentState;

    public OverlayToolMode ToolMode { get; private set; } = OverlayToolMode.Idle;

    public DrawingStyle CurrentStyle { get; set; } = DrawingStyle.Default;

    public void Show()
    {
        _overlayCoordinator.ShowOverlays();
        AttachWindows();
        RenderAll();
    }

    public void ActivateFreehand()
    {
        Show();
        ToolMode = OverlayToolMode.Freehand;

        foreach (var window in _overlayCoordinator.Windows)
        {
            window.SetInteractive(isInteractive: true);
        }
    }

    public void ExitDrawingMode()
    {
        CancelActiveStroke();
        ToolMode = OverlayToolMode.Idle;

        foreach (var window in _overlayCoordinator.Windows)
        {
            window.SetInteractive(isInteractive: false);
        }
    }

    public void Clear()
    {
        CancelActiveStroke();
        if (_history.CurrentState.Elements.Count == 0)
        {
            return;
        }

        _history.Execute(ClearCanvasCommand.FromState(_history.CurrentState));
        RenderAll();
    }

    public bool Undo()
    {
        CancelActiveStroke();
        var changed = _history.Undo();
        if (changed)
        {
            RenderAll();
        }

        return changed;
    }

    public bool Redo()
    {
        CancelActiveStroke();
        var changed = _history.Redo();
        if (changed)
        {
            RenderAll();
        }

        return changed;
    }

    private void AttachWindows()
    {
        foreach (var window in _overlayCoordinator.Windows)
        {
            if (!_attachedWindows.Add(window))
            {
                continue;
            }

            window.MouseLeftButtonDown += OnMouseLeftButtonDown;
            window.MouseMove += OnMouseMove;
            window.MouseLeftButtonUp += OnMouseLeftButtonUp;
            window.KeyDown += OnKeyDown;
            window.Closed += OnWindowClosed;
        }
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        if (sender is not OverlayWindow window)
        {
            return;
        }

        window.MouseLeftButtonDown -= OnMouseLeftButtonDown;
        window.MouseMove -= OnMouseMove;
        window.MouseLeftButtonUp -= OnMouseLeftButtonUp;
        window.KeyDown -= OnKeyDown;
        window.Closed -= OnWindowClosed;
        _attachedWindows.Remove(window);

        if (_activeWindow == window)
        {
            _activeWindow = null;
            _activePoints.Clear();
        }
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ToolMode != OverlayToolMode.Freehand || sender is not OverlayWindow window)
        {
            return;
        }

        _activeWindow = window;
        _activePoints.Clear();
        _activePoints.Add(ToVirtualPoint(window, e.GetPosition(window)));
        window.CaptureMouse();
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_activeWindow is null || sender != _activeWindow || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        _activePoints.Add(ToVirtualPoint(_activeWindow, e.GetPosition(_activeWindow)));
        RenderPreview(_activeWindow);
        e.Handled = true;
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_activeWindow is null || sender != _activeWindow)
        {
            return;
        }

        _activePoints.Add(ToVirtualPoint(_activeWindow, e.GetPosition(_activeWindow)));
        FinalizeActiveStroke();
        e.Handled = true;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            ExitDrawingMode();
            e.Handled = true;
        }
    }

    private void FinalizeActiveStroke()
    {
        if (_activeWindow is not null)
        {
            _activeWindow.ReleaseMouseCapture();
        }

        if (_activePoints.Count > 0)
        {
            var points = _strokeProcessor.Process(
                _activePoints,
                minimumDistance: 1.5,
                smoothingEnabled: true,
                smoothingStrength: 0.35);

            var element = new FreehandStrokeElement(
                Guid.NewGuid(),
                points,
                CurrentStyle,
                DrawingElementMetadata.CreateNow());

            _history.Execute(new AddDrawingElementCommand(element));
        }

        _activePoints.Clear();
        _activeWindow = null;
        RenderAll();
    }

    private void CancelActiveStroke()
    {
        if (_activeWindow is not null)
        {
            _activeWindow.ReleaseMouseCapture();
        }

        _activeWindow = null;
        _activePoints.Clear();
        RenderAll();
    }

    private void RenderPreview(OverlayWindow window)
    {
        var preview = _renderer.RenderStrokePreview(_activePoints, CurrentStyle, window.Left, window.Top);
        var visuals = CurrentState.Elements.Select(element => _renderer.Render(element, window.Left, window.Top));
        window.VisualHost.SetVisuals(visuals, preview);
    }

    private void RenderAll()
    {
        foreach (var window in _overlayCoordinator.Windows)
        {
            var visuals = CurrentState.Elements.Select(element => _renderer.Render(element, window.Left, window.Top));
            window.VisualHost.SetVisuals(visuals, activePreview: null);
        }
    }

    private static CanvasPoint ToVirtualPoint(Window window, Point point)
    {
        return new CanvasPoint(window.Left + point.X, window.Top + point.Y);
    }
}
