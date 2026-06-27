using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.History;
using ScreenMarker.Rendering.Wpf.Notebook;
using ScreenMarker.Rendering.Wpf.Overlay;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Wpf.Input;

public sealed class OverlayDrawingController : IOverlayDrawingController
{
    private readonly IOverlayCoordinator _overlayCoordinator;
    private readonly WpfDrawingElementRenderer _renderer;
    private readonly NotebookThemeRegistry _notebookThemes;
    private readonly FreehandStrokeProcessor _strokeProcessor = new();
    private readonly HashSet<OverlayWindow> _attachedWindows = [];
    private readonly List<CanvasPoint> _activePoints = [];
    private readonly CommandHistory _history = new(maximumUndoActions: 200);
    private OverlayWindow? _activeWindow;
    private CanvasPoint? _shapeStart;
    private CanvasPoint? _shapeCurrent;

    public OverlayDrawingController(
        IOverlayCoordinator overlayCoordinator,
        WpfDrawingElementRenderer renderer,
        NotebookThemeRegistry notebookThemes)
    {
        _overlayCoordinator = overlayCoordinator ?? throw new ArgumentNullException(nameof(overlayCoordinator));
        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        _notebookThemes = notebookThemes ?? throw new ArgumentNullException(nameof(notebookThemes));
        _overlayCoordinator.WindowsChanged += OnOverlayWindowsChanged;
    }

    public DrawingCanvasState CurrentState => _history.CurrentState;

    public OverlayToolMode ToolMode { get; private set; } = OverlayToolMode.Idle;

    public bool IsNotebookModeEnabled { get; private set; }

    public DrawingStyle CurrentStyle { get; set; } = DrawingStyle.Default;

    public void SetHistoryLimit(int maximumUndoActions)
    {
        _history.MaximumUndoActions = maximumUndoActions;
    }

    public void Show()
    {
        _overlayCoordinator.ShowOverlays();
        AttachWindows();
        ApplyNotebookModeToWindows();
        ApplyWindowInteractivity();
        RenderAll();
    }

    public void ActivateFreehand()
    {
        ActivateTool(OverlayToolMode.Freehand);
    }

    public void ActivateLine()
    {
        ActivateTool(OverlayToolMode.Line);
    }

    public void ActivateArrow()
    {
        ActivateTool(OverlayToolMode.Arrow);
    }

    public void ActivateRectangle()
    {
        ActivateTool(OverlayToolMode.Rectangle);
    }

    public void ToggleNotebookMode()
    {
        if (IsNotebookModeEnabled)
        {
            ExitNotebookMode();
        }
        else
        {
            EnterNotebookMode();
        }
    }

    public void EnterNotebookMode()
    {
        Show();
        CancelActiveAction();
        IsNotebookModeEnabled = true;

        if (ToolMode == OverlayToolMode.Idle)
        {
            ToolMode = OverlayToolMode.Freehand;
        }

        ApplyNotebookModeToWindows();
        ApplyWindowInteractivity();
        RenderAll();
    }

    public void ExitNotebookMode()
    {
        CancelActiveAction();
        IsNotebookModeEnabled = false;
        ToolMode = OverlayToolMode.Idle;
        ApplyNotebookModeToWindows();
        ApplyWindowInteractivity();
        RenderAll();
    }

    public void ExitDrawingMode()
    {
        CancelActiveAction();
        IsNotebookModeEnabled = false;
        ToolMode = OverlayToolMode.Idle;
        ApplyNotebookModeToWindows();
        ApplyWindowInteractivity();
        RenderAll();
    }

    public void Clear()
    {
        CancelActiveAction();
        if (_history.CurrentState.Elements.Count == 0)
        {
            return;
        }

        _history.Execute(ClearCanvasCommand.FromState(_history.CurrentState));
        RenderAll();
    }

    public bool Undo()
    {
        CancelActiveAction();
        var changed = _history.Undo();
        if (changed)
        {
            RenderAll();
        }

        return changed;
    }

    public bool Redo()
    {
        CancelActiveAction();
        var changed = _history.Redo();
        if (changed)
        {
            RenderAll();
        }

        return changed;
    }

    private void ActivateTool(OverlayToolMode mode)
    {
        Show();
        CancelActiveAction();
        ToolMode = mode;
        ApplyWindowInteractivity();
    }

    private void ApplyWindowInteractivity()
    {
        var isInteractive = ToolMode != OverlayToolMode.Idle || IsNotebookModeEnabled;
        foreach (var window in _overlayCoordinator.Windows)
        {
            window.SetInteractive(isInteractive);
        }
    }

    private void ApplyNotebookModeToWindows()
    {
        var theme = IsNotebookModeEnabled ? _notebookThemes.GetRequired("ruled") : null;

        foreach (var window in _overlayCoordinator.Windows)
        {
            window.SetNotebookMode(IsNotebookModeEnabled, theme);
        }
    }

    private void OnOverlayWindowsChanged(object? sender, EventArgs e)
    {
        AttachWindows();
        ApplyNotebookModeToWindows();
        ApplyWindowInteractivity();
        RenderAll();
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
            _shapeStart = null;
            _shapeCurrent = null;
        }
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ToolMode == OverlayToolMode.Idle || sender is not OverlayWindow window)
        {
            return;
        }

        var point = ToVirtualPoint(window, e.GetPosition(window));
        _activeWindow = window;
        _activePoints.Clear();
        _activePoints.Add(point);
        _shapeStart = point;
        _shapeCurrent = point;
        window.CaptureMouse();
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_activeWindow is null || sender != _activeWindow || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var point = ToVirtualPoint(_activeWindow, e.GetPosition(_activeWindow));
        _shapeCurrent = point;

        if (ToolMode == OverlayToolMode.Freehand)
        {
            _activePoints.Add(point);
        }

        RenderPreview(_activeWindow);
        e.Handled = true;
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_activeWindow is null || sender != _activeWindow)
        {
            return;
        }

        var point = ToVirtualPoint(_activeWindow, e.GetPosition(_activeWindow));
        _shapeCurrent = point;

        if (ToolMode == OverlayToolMode.Freehand)
        {
            _activePoints.Add(point);
            FinalizeActiveStroke();
        }
        else
        {
            FinalizeActiveShape();
        }

        e.Handled = true;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (HasActiveAction)
            {
                CancelActiveAction();
            }
            else if (IsNotebookModeEnabled)
            {
                ExitNotebookMode();
            }
            else
            {
                ExitDrawingMode();
            }

            e.Handled = true;
        }
    }

    private bool HasActiveAction => _activeWindow is not null;

    private void FinalizeActiveStroke()
    {
        ReleaseActiveCapture();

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

        ClearActiveData();
        RenderAll();
    }

    private void FinalizeActiveShape()
    {
        ReleaseActiveCapture();

        if (_shapeStart is { } start && _shapeCurrent is { } current && start.DistanceTo(current) >= 1)
        {
            var element = CreateShapeElement(Guid.NewGuid(), start, current);
            _history.Execute(new AddDrawingElementCommand(element));
        }

        ClearActiveData();
        RenderAll();
    }

    private void CancelActiveAction()
    {
        ReleaseActiveCapture();
        ClearActiveData();
        RenderAll();
    }

    private void ReleaseActiveCapture()
    {
        if (_activeWindow is not null)
        {
            _activeWindow.ReleaseMouseCapture();
        }
    }

    private void ClearActiveData()
    {
        _activeWindow = null;
        _activePoints.Clear();
        _shapeStart = null;
        _shapeCurrent = null;
    }

    private void RenderPreview(OverlayWindow window)
    {
        var preview = ToolMode == OverlayToolMode.Freehand
            ? _renderer.RenderStrokePreview(_activePoints, CurrentStyle, window.Left, window.Top)
            : CreateShapePreview(window);

        var visuals = CurrentState.Elements.Select(element => _renderer.Render(element, window.Left, window.Top));
        window.VisualHost.SetVisuals(visuals, preview);
    }

    private DrawingVisual? CreateShapePreview(OverlayWindow window)
    {
        if (_shapeStart is not { } start || _shapeCurrent is not { } current)
        {
            return null;
        }

        return _renderer.RenderShapePreview(CreateShapeElement(Guid.Empty, start, current), window.Left, window.Top);
    }

    private void RenderAll()
    {
        foreach (var window in _overlayCoordinator.Windows)
        {
            var visuals = CurrentState.Elements.Select(element => _renderer.Render(element, window.Left, window.Top));
            window.VisualHost.SetVisuals(visuals, activePreview: null);
        }
    }

    private IDrawingElement CreateShapeElement(Guid id, CanvasPoint start, CanvasPoint end)
    {
        return ToolMode switch
        {
            OverlayToolMode.Line => new LineElement(id, start, end, CurrentStyle, DrawingElementMetadata.CreateNow()),
            OverlayToolMode.Arrow => new ArrowElement(id, start, end, CurrentStyle, DrawingElementMetadata.CreateNow()),
            OverlayToolMode.Rectangle => new RectangleElement(id, CanvasRect.FromPoints(start, end), CurrentStyle, fill: null, DrawingElementMetadata.CreateNow()),
            _ => throw new InvalidOperationException($"Tool mode '{ToolMode}' does not create a drag shape."),
        };
    }

    private static CanvasPoint ToVirtualPoint(Window window, Point point)
    {
        return new CanvasPoint(window.Left + point.X, window.Top + point.Y);
    }
}
