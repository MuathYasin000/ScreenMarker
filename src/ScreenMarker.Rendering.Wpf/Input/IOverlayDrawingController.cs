using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.History;
using ScreenMarker.Rendering.Wpf.Diagnostics;

namespace ScreenMarker.Rendering.Wpf.Input;

public interface IOverlayDrawingController : IDisposable
{
    event EventHandler? InputCaptureStateChanged;

    event EventHandler<int>? PaletteShortcutSelected;

    DrawingCanvasState CurrentState { get; }

    OverlayToolMode ToolMode { get; }

    bool IsNotebookModeEnabled { get; }

    bool IsInputCaptureActive { get; }

    DrawingStyle CurrentStyle { get; set; }

    void SetHistoryLimit(int maximumUndoActions);

    void ConfigureFreehandInput(double minimumPointDistance, bool smoothingEnabled, double smoothingStrength);

    void ConfigurePreviewFrameRate(int activeFrameRateLimit);

    void SetDrawingColor(ColorRgba color);

    void SetDrawingThickness(double thickness);

    double AdjustDrawingThicknessByWheelDelta(int wheelDelta);

    bool TrySetPaletteColor(int shortcutNumber);

    OverlayDrawingDiagnostics CaptureDiagnostics();

    void Show();

    void ActivateFreehand();

    void ActivateEraser();

    void ActivateLine();

    void ActivateArrow();

    void ActivateRectangle();

    void ToggleNotebookMode();

    void EnterNotebookMode();

    void ExitNotebookMode();

    void ExitDrawingMode();

    void Clear();

    bool Undo();

    bool Redo();
}
