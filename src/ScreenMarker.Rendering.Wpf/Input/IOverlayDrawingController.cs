using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.History;

namespace ScreenMarker.Rendering.Wpf.Input;

public interface IOverlayDrawingController
{
    DrawingCanvasState CurrentState { get; }

    OverlayToolMode ToolMode { get; }

    DrawingStyle CurrentStyle { get; set; }

    void Show();

    void ActivateFreehand();

    void ExitDrawingMode();

    void Clear();

    bool Undo();

    bool Redo();
}
