using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.History;
using ScreenMarker.Rendering.Wpf.Diagnostics;
using ScreenMarker.Rendering.Wpf.Notebook;
using ScreenMarker.Rendering.Wpf.Overlay;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Wpf.Input;

public sealed class OverlayDrawingController : IOverlayDrawingController
{
    private const double DefaultMinimumPointDistance = 1.5;
    private const double MinimumAllowedPointDistance = 0.75;
    private const double MaximumAllowedPointDistance = 12;
    private const double DefaultSmoothingStrength = 0.35;
    private const int DefaultPreviewFrameRate = 144;
    private const int MinimumPreviewFrameRate = 15;
    private const int MaximumPreviewFrameRate = 240;
    private const int FreehandPreviewChunkPointCount = 128;
    private const int FreehandPreviewTailPointCount = 32;
    private const double MinimumDrawingThickness = 1;
    private const double MaximumDrawingThickness = 96;
    private const double MouseWheelThicknessStep = 1;
    private const double EraserRadius = 12;
    private const string PenCursorResourceName = "ScreenMarker.Rendering.Wpf.Assets.Pen.cur";
    private const string EraserCursorResourceName = "ScreenMarker.Rendering.Wpf.Assets.Eraser.cur";
    private const string LineCursorResourceName = "ScreenMarker.Rendering.Wpf.Assets.Line.cur";
    private const string ArrowCursorResourceName = "ScreenMarker.Rendering.Wpf.Assets.Arrow.cur";
    private const string RectangleCursorResourceName = "ScreenMarker.Rendering.Wpf.Assets.Rectangle.cur";

    private static readonly Lazy<Cursor> PenCursor = new(() => LoadCursorResource(PenCursorResourceName, Cursors.Pen));
    private static readonly Lazy<Cursor> EraserCursor = new(() => LoadCursorResource(EraserCursorResourceName, Cursors.Cross));
    private static readonly Lazy<Cursor> LineCursor = new(() => LoadCursorResource(LineCursorResourceName, Cursors.Cross));
    private static readonly Lazy<Cursor> ArrowCursor = new(() => LoadCursorResource(ArrowCursorResourceName, Cursors.UpArrow));
    private static readonly Lazy<Cursor> RectangleCursor = new(() => LoadCursorResource(RectangleCursorResourceName, Cursors.SizeNWSE));

    private readonly IOverlayCoordinator _overlayCoordinator;
    private readonly WpfDrawingElementRenderer _renderer;
    private readonly NotebookThemeRegistry _notebookThemes;
    private readonly FreehandStrokeProcessor _strokeProcessor = new();
    private readonly HashSet<OverlayWindow> _attachedWindows = [];
    private readonly List<CanvasPoint> _activePoints = [];
    private readonly HashSet<Guid> _activeEraseElementIds = [];
    private readonly CommandHistory _history = new(maximumUndoActions: 200);
    private OverlayWindow? _activeWindow;
    private CanvasPoint? _shapeStart;
    private CanvasPoint? _shapeCurrent;
    private long _lastPreviewRender;
    private long _minimumPreviewFrameTicks = PreviewFrameTicks(DefaultPreviewFrameRate);
    private bool _isPreviewPending;
    private bool _hasPreviewTail;
    private int _activePreviewChunkStartIndex;
    private DrawingStyle _activePreviewStyle = DrawingStyle.Default;
    private double _minimumPointDistance = DefaultMinimumPointDistance;
    private bool _smoothingEnabled = true;
    private double _smoothingStrength = DefaultSmoothingStrength;
    private bool _disposed;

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

    public event EventHandler? InputCaptureStateChanged;

    public event EventHandler<int>? PaletteShortcutSelected;

    public DrawingCanvasState CurrentState => _history.CurrentState;

    public OverlayToolMode ToolMode { get; private set; } = OverlayToolMode.Idle;

    public bool IsNotebookModeEnabled { get; private set; }

    public bool IsInputCaptureActive => ToolMode != OverlayToolMode.Idle || IsNotebookModeEnabled;

    public DrawingStyle CurrentStyle { get; set; } = DrawingStyle.Default;

    public void SetHistoryLimit(int maximumUndoActions)
    {
        ThrowIfDisposed();
        _history.MaximumUndoActions = maximumUndoActions;
    }

    public void ConfigureFreehandInput(double minimumPointDistance, bool smoothingEnabled, double smoothingStrength)
    {
        ThrowIfDisposed();
        _minimumPointDistance = double.IsNaN(minimumPointDistance)
            ? DefaultMinimumPointDistance
            : Math.Clamp(minimumPointDistance, MinimumAllowedPointDistance, MaximumAllowedPointDistance);
        _smoothingEnabled = smoothingEnabled;
        _smoothingStrength = double.IsNaN(smoothingStrength)
            ? DefaultSmoothingStrength
            : Math.Clamp(smoothingStrength, 0, 0.85);
    }

    public void ConfigurePreviewFrameRate(int activeFrameRateLimit)
    {
        ThrowIfDisposed();
        _minimumPreviewFrameTicks = PreviewFrameTicks(
            Math.Clamp(activeFrameRateLimit, MinimumPreviewFrameRate, MaximumPreviewFrameRate));
    }

    public void SetDrawingColor(ColorRgba color)
    {
        ThrowIfDisposed();
        CurrentStyle = CurrentStyle with { Color = color };
    }

    public void SetDrawingThickness(double thickness)
    {
        ThrowIfDisposed();
        if (thickness <= 0 || double.IsNaN(thickness) || double.IsInfinity(thickness))
        {
            throw new ArgumentOutOfRangeException(nameof(thickness), thickness, "Drawing thickness must be a finite positive value.");
        }

        CurrentStyle = CurrentStyle with { Thickness = thickness };
    }

    public double AdjustDrawingThicknessByWheelDelta(int wheelDelta)
    {
        ThrowIfDisposed();
        if (wheelDelta == 0)
        {
            return CurrentStyle.Thickness;
        }

        var wheelSteps = Math.Max(1, Math.Abs((double)wheelDelta) / Mouse.MouseWheelDeltaForOneLine);
        var thicknessDelta = Math.Sign(wheelDelta) * wheelSteps * MouseWheelThicknessStep;
        var nextThickness = Math.Clamp(
            CurrentStyle.Thickness + thicknessDelta,
            MinimumDrawingThickness,
            MaximumDrawingThickness);
        CurrentStyle = CurrentStyle with { Thickness = nextThickness };
        return nextThickness;
    }

    public bool TrySetPaletteColor(int shortcutNumber)
    {
        ThrowIfDisposed();
        if (!OverlayColorPalette.TryGetColor(shortcutNumber, out var color))
        {
            return false;
        }

        SetDrawingColor(color);
        return true;
    }

    public OverlayDrawingDiagnostics CaptureDiagnostics()
    {
        ThrowIfDisposed();
        return OverlayDrawingDiagnostics.From(CurrentState, ToolMode, IsNotebookModeEnabled);
    }

    public void Show()
    {
        Show(renderAll: true);
    }

    private void Show(bool renderAll)
    {
        ThrowIfDisposed();
        var hadWindows = _overlayCoordinator.OverlayCount > 0;
        var hadHiddenWindows = _overlayCoordinator.Windows.Any(window => !window.IsVisible);

        _overlayCoordinator.ShowOverlays();
        AttachWindows();
        ApplyNotebookModeToWindows();
        ApplyWindowInteractivity();

        if (renderAll || !hadWindows || hadHiddenWindows)
        {
            RenderAll();
        }
    }

    public void ActivateFreehand()
    {
        ThrowIfDisposed();
        ActivateTool(OverlayToolMode.Freehand);
    }

    public void ActivateEraser()
    {
        ThrowIfDisposed();
        ActivateTool(OverlayToolMode.Eraser);
    }

    public void ActivateLine()
    {
        ThrowIfDisposed();
        ActivateTool(OverlayToolMode.Line);
    }

    public void ActivateArrow()
    {
        ThrowIfDisposed();
        ActivateTool(OverlayToolMode.Arrow);
    }

    public void ActivateRectangle()
    {
        ThrowIfDisposed();
        ActivateTool(OverlayToolMode.Rectangle);
    }

    public void ToggleNotebookMode()
    {
        ThrowIfDisposed();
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
        ThrowIfDisposed();
        var wasInputCaptureActive = IsInputCaptureActive;
        CancelActiveAction(renderAfterCancel: false);
        IsNotebookModeEnabled = true;

        if (ToolMode == OverlayToolMode.Idle)
        {
            ToolMode = OverlayToolMode.Freehand;
        }

        NotifyInputCaptureStateChanged(wasInputCaptureActive);
        Show();
    }

    public void ExitNotebookMode()
    {
        ThrowIfDisposed();
        var wasInputCaptureActive = IsInputCaptureActive;
        CancelActiveAction(renderAfterCancel: false);
        IsNotebookModeEnabled = false;
        ToolMode = OverlayToolMode.Idle;
        NotifyInputCaptureStateChanged(wasInputCaptureActive);
        ApplyNotebookModeToWindows();
        ApplyWindowInteractivity();
        RenderAll();
    }

    public void ExitDrawingMode()
    {
        ThrowIfDisposed();
        var wasInputCaptureActive = IsInputCaptureActive;
        CancelActiveAction(renderAfterCancel: false);
        IsNotebookModeEnabled = false;
        ToolMode = OverlayToolMode.Idle;
        NotifyInputCaptureStateChanged(wasInputCaptureActive);
        ApplyNotebookModeToWindows();
        ApplyWindowInteractivity();
        RenderAll();
    }

    public void Clear()
    {
        ThrowIfDisposed();
        var canceledPreview = CancelActiveAction(renderAfterCancel: false);
        if (_history.CurrentState.Elements.Count == 0)
        {
            if (canceledPreview)
            {
                RenderAll();
            }

            return;
        }

        _history.Execute(ClearCanvasCommand.FromState(_history.CurrentState));
        RenderAll();
    }

    public bool Undo()
    {
        ThrowIfDisposed();
        var canceledPreview = CancelActiveAction(renderAfterCancel: false);
        var changed = _history.Undo();
        if (changed || canceledPreview)
        {
            RenderAll();
        }

        return changed;
    }

    public bool Redo()
    {
        ThrowIfDisposed();
        var canceledPreview = CancelActiveAction(renderAfterCancel: false);
        var changed = _history.Redo();
        if (changed || canceledPreview)
        {
            RenderAll();
        }

        return changed;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _overlayCoordinator.WindowsChanged -= OnOverlayWindowsChanged;
        ReleaseActiveCapture();
        ClearActiveData();

        foreach (var window in _attachedWindows.ToArray())
        {
            DetachWindow(window);
        }

        _disposed = true;
    }

    private void ActivateTool(OverlayToolMode mode)
    {
        ThrowIfDisposed();
        var wasInputCaptureActive = IsInputCaptureActive;
        CancelActiveAction();
        ToolMode = mode;
        NotifyInputCaptureStateChanged(wasInputCaptureActive);
        Show(renderAll: false);
    }

    private void NotifyInputCaptureStateChanged(bool wasInputCaptureActive)
    {
        if (wasInputCaptureActive != IsInputCaptureActive)
        {
            InputCaptureStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ApplyWindowInteractivity()
    {
        var isInteractive = ToolMode != OverlayToolMode.Idle || IsNotebookModeEnabled;
        var cursor = GetCursorForCurrentMode();
        foreach (var window in _overlayCoordinator.Windows)
        {
            window.SetInteractive(isInteractive);
            window.Cursor = cursor;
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
        if (_disposed)
        {
            return;
        }

        AttachWindows();
        ApplyNotebookModeToWindows();
        ApplyWindowInteractivity();
        RenderAll();
    }

    private void AttachWindows()
    {
        if (_disposed)
        {
            return;
        }

        foreach (var window in _overlayCoordinator.Windows)
        {
            if (!_attachedWindows.Add(window))
            {
                continue;
            }

            window.MouseLeftButtonDown += OnMouseLeftButtonDown;
            window.MouseMove += OnMouseMove;
            window.MouseLeftButtonUp += OnMouseLeftButtonUp;
            window.MouseWheel += OnMouseWheel;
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

        DetachWindow(window);

        if (_activeWindow == window)
        {
            CancelPendingPreview();
            _activeWindow = null;
            _activePoints.Clear();
            _hasPreviewTail = false;
            _activeEraseElementIds.Clear();
            _activePreviewChunkStartIndex = 0;
            _shapeStart = null;
            _shapeCurrent = null;
        }
    }

    private void DetachWindow(OverlayWindow window)
    {
        if (!_attachedWindows.Remove(window))
        {
            return;
        }

        window.MouseLeftButtonDown -= OnMouseLeftButtonDown;
        window.MouseMove -= OnMouseMove;
        window.MouseLeftButtonUp -= OnMouseLeftButtonUp;
        window.MouseWheel -= OnMouseWheel;
        window.KeyDown -= OnKeyDown;
        window.Closed -= OnWindowClosed;
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        if (ToolMode == OverlayToolMode.Idle || sender is not OverlayWindow window)
        {
            return;
        }

        var point = ToVirtualPoint(window, e.GetPosition(window));

        if (ToolMode == OverlayToolMode.Eraser)
        {
            BeginErase(window, point);
            e.Handled = true;
            return;
        }

        _activeWindow = window;
        _activePoints.Clear();
        _hasPreviewTail = false;
        _activePoints.Add(point);
        _shapeStart = point;
        _shapeCurrent = point;
        _lastPreviewRender = 0;
        _activePreviewChunkStartIndex = 0;
        _activePreviewStyle = CurrentStyle;
        window.VisualHost.ClearActivePreview();
        window.CaptureMouse();
        if (ToolMode == OverlayToolMode.Freehand)
        {
            RenderPreview(window);
        }

        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        if (_activeWindow is null || sender != _activeWindow || e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var point = ToVirtualPoint(_activeWindow, e.GetPosition(_activeWindow));
        _shapeCurrent = point;

        if (ToolMode == OverlayToolMode.Eraser)
        {
            EraseAtPoint(point);
        }
        else if (ToolMode == OverlayToolMode.Freehand)
        {
            AddPreviewPoint(point);
        }

        if (ToolMode != OverlayToolMode.Eraser)
        {
            RequestPreview(_activeWindow);
        }

        e.Handled = true;
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        if (_activeWindow is null || sender != _activeWindow)
        {
            return;
        }

        var point = ToVirtualPoint(_activeWindow, e.GetPosition(_activeWindow));
        _shapeCurrent = point;

        if (ToolMode == OverlayToolMode.Eraser)
        {
            EraseAtPoint(point);
            FinalizeActiveErase();
        }
        else if (ToolMode == OverlayToolMode.Freehand)
        {
            AddPreviewPoint(point, force: true);
            FinalizeActiveStroke();
        }
        else
        {
            FinalizeActiveShape();
        }

        e.Handled = true;
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_disposed || sender is not OverlayWindow)
        {
            return;
        }

        AdjustDrawingThicknessByWheelDelta(e.Delta);
        if (_activeWindow is not null && ToolMode != OverlayToolMode.Eraser)
        {
            RenderPreview(_activeWindow);
        }

        e.Handled = true;
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        if (e.Key == Key.Escape)
        {
            ExitDrawingMode();
            e.Handled = true;
        }
        else if (OverlayColorPalette.TryGetShortcutNumber(e.Key, out var shortcutNumber))
        {
            if (TrySetPaletteColor(shortcutNumber))
            {
                PaletteShortcutSelected?.Invoke(this, shortcutNumber);
            }

            e.Handled = true;
        }
    }

    private bool HasActiveAction => _activeWindow is not null;

    private void BeginErase(OverlayWindow window, CanvasPoint point)
    {
        _activeWindow = window;
        _activePoints.Clear();
        _hasPreviewTail = false;
        _activeEraseElementIds.Clear();
        _shapeStart = null;
        _shapeCurrent = null;
        _lastPreviewRender = 0;
        window.VisualHost.ClearActivePreview();
        window.CaptureMouse();
        EraseAtPoint(point);
    }

    private void EraseAtPoint(CanvasPoint point)
    {
        var newlyErased = CurrentState.Elements
            .Where(element => !_activeEraseElementIds.Contains(element.Id))
            .Where(element => DrawingElementHitTester.HitTest(element, point, EraserRadius))
            .Select(element => element.Id)
            .ToArray();

        if (newlyErased.Length == 0)
        {
            return;
        }

        foreach (var elementId in newlyErased)
        {
            _activeEraseElementIds.Add(elementId);
        }

        RenderAll(_activeEraseElementIds);
    }

    private void FinalizeActiveErase()
    {
        ReleaseActiveCapture();

        if (_activeEraseElementIds.Count > 0)
        {
            _history.Execute(RemoveDrawingElementsCommand.FromElementIds(CurrentState, _activeEraseElementIds));
        }

        ClearActiveData();
        RenderAll();
    }

    private void FinalizeActiveStroke()
    {
        ReleaseActiveCapture();

        if (_activePoints.Count > 0)
        {
            var points = _strokeProcessor.Process(
                _activePoints,
                _minimumPointDistance,
                _smoothingEnabled,
                _smoothingStrength);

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

    private bool CancelActiveAction(bool renderAfterCancel = true)
    {
        var hadActiveData = HasActiveAction
            || _activePoints.Count > 0
            || _activeEraseElementIds.Count > 0
            || _shapeStart is not null
            || _shapeCurrent is not null;

        ReleaseActiveCapture();
        ClearActiveData();

        if (hadActiveData && renderAfterCancel)
        {
            RenderAll();
        }

        return hadActiveData;
    }

    private void ReleaseActiveCapture()
    {
        if (_activeWindow is { IsMouseCaptured: true })
        {
            _activeWindow.ReleaseMouseCapture();
        }
    }

    private void ClearActiveData()
    {
        CancelPendingPreview();
        _activeWindow?.VisualHost.ClearActivePreview();
        _activeWindow = null;
        _activePoints.Clear();
        _hasPreviewTail = false;
        _activeEraseElementIds.Clear();
        _activePreviewChunkStartIndex = 0;
        _activePreviewStyle = CurrentStyle;
        _shapeStart = null;
        _shapeCurrent = null;
        _lastPreviewRender = 0;
    }

    private void RenderPreview(OverlayWindow window)
    {
        CancelPendingPreview();
        _lastPreviewRender = Stopwatch.GetTimestamp();
        if (ToolMode == OverlayToolMode.Freehand)
        {
            RenderFreehandPreview(window);
            return;
        }

        var previewElement = CreateShapePreview();
        if (previewElement is null)
        {
            window.VisualHost.ClearActivePreview();
            return;
        }

        window.VisualHost.RenderActivePreview(context =>
            _renderer.DrawShapePreview(context, previewElement, window.Left, window.Top));
    }

    private void RenderFreehandPreview(OverlayWindow window)
    {
        if (_activePoints.Count == 0)
        {
            window.VisualHost.ClearActivePreview();
            return;
        }

        if (_activePreviewStyle != CurrentStyle)
        {
            window.VisualHost.ClearActivePreview();
            _activePreviewChunkStartIndex = 0;
            _activePreviewStyle = CurrentStyle;
        }

        CommitFreehandPreviewChunks(window);

        var tailStartIndex = Math.Min(_activePreviewChunkStartIndex, Math.Max(0, _activePoints.Count - 1));
        var tailCount = _activePoints.Count - tailStartIndex;
        window.VisualHost.RenderActivePreview(context =>
            _renderer.DrawStrokePreviewSegment(
                context,
                _activePoints,
                tailStartIndex,
                tailCount,
                _activePreviewStyle,
                window.Left,
                window.Top));
    }

    private void CommitFreehandPreviewChunks(OverlayWindow window)
    {
        while (_activePoints.Count - _activePreviewChunkStartIndex > FreehandPreviewChunkPointCount + FreehandPreviewTailPointCount)
        {
            var chunk = _renderer.RenderStrokePreviewSegment(
                _activePoints,
                _activePreviewChunkStartIndex,
                FreehandPreviewChunkPointCount + 1,
                _activePreviewStyle,
                window.Left,
                window.Top);

            window.VisualHost.AppendActivePreviewChunk(chunk);
            _activePreviewChunkStartIndex += FreehandPreviewChunkPointCount;
        }
    }

    private IDrawingElement? CreateShapePreview()
    {
        if (_shapeStart is not { } start || _shapeCurrent is not { } current)
        {
            return null;
        }

        return CreateShapeElement(Guid.Empty, start, current);
    }

    private void RenderAll(IReadOnlySet<Guid>? excludedElementIds = null)
    {
        var elements = excludedElementIds is { Count: > 0 }
            ? CurrentState.Elements.Where(element => !excludedElementIds.Contains(element.Id)).ToArray()
            : CurrentState.Elements;
        foreach (var window in _overlayCoordinator.Windows)
        {
            window.VisualHost.SetDrawingElements(elements, _renderer, window.Left, window.Top, activePreview: null);
        }
    }

    private void AddPreviewPoint(CanvasPoint point, bool force = false)
    {
        if (_activePoints.Count == 0)
        {
            _activePoints.Add(point);
            return;
        }

        var previewMinimumDistance = Math.Max(MinimumAllowedPointDistance, _minimumPointDistance * 0.75);
        if (_hasPreviewTail)
        {
            _activePoints[^1] = point;
            _hasPreviewTail = !force && _activePoints[^2].DistanceTo(point) < previewMinimumDistance;
        }
        else if (_activePoints[^1] != point)
        {
            _hasPreviewTail = !force && _activePoints[^1].DistanceTo(point) < previewMinimumDistance;
            _activePoints.Add(point);
        }
    }

    private static long PreviewFrameTicks(int framesPerSecond) =>
        (long)Math.Ceiling((double)Stopwatch.Frequency / framesPerSecond);

    private bool CanRenderPreview() =>
        Stopwatch.GetTimestamp() - _lastPreviewRender >= _minimumPreviewFrameTicks;

    private void RequestPreview(OverlayWindow window)
    {
        if (CanRenderPreview())
        {
            RenderPreview(window);
        }
        else if (!_isPreviewPending)
        {
            // Flush the latest point even if the pointer pauses before another move arrives.
            _isPreviewPending = true;
            CompositionTarget.Rendering += OnPreviewFrame;
        }
    }

    private void OnPreviewFrame(object? sender, EventArgs e)
    {
        if (_activeWindow is { } window && CanRenderPreview())
        {
            RenderPreview(window);
        }
    }

    private void CancelPendingPreview()
    {
        if (_isPreviewPending)
        {
            CompositionTarget.Rendering -= OnPreviewFrame;
            _isPreviewPending = false;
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

    private Cursor GetCursorForCurrentMode()
    {
        return ToolMode switch
        {
            OverlayToolMode.Freehand => PenCursor.Value,
            OverlayToolMode.Eraser => EraserCursor.Value,
            OverlayToolMode.Line => LineCursor.Value,
            OverlayToolMode.Arrow => ArrowCursor.Value,
            OverlayToolMode.Rectangle => RectangleCursor.Value,
            _ when IsNotebookModeEnabled => PenCursor.Value,
            _ => Cursors.Arrow,
        };
    }

    private static Cursor LoadCursorResource(string resourceName, Cursor fallback)
    {
        try
        {
            using var stream = typeof(OverlayDrawingController).Assembly.GetManifestResourceStream(resourceName);
            return stream is null ? fallback : new Cursor(stream);
        }
        catch (IOException)
        {
            return fallback;
        }
        catch (NotSupportedException)
        {
            return fallback;
        }
        catch (ArgumentException)
        {
            return fallback;
        }
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
