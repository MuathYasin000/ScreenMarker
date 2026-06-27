using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.History;

namespace ScreenMarker.Rendering.Wpf.Input;

public interface IOverlayDrawingController
{
    DrawingCanvasState CurrentState { get; }

    OverlayToolMode ToolMode { get; }

    bool IsNotebookModeEnabled { get; }

    DrawingStyle CurrentStyle { get; set; }

    void SetHistoryLimit(int maximumUndoActions);

    void Show();

    void ActivateFreehand();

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
