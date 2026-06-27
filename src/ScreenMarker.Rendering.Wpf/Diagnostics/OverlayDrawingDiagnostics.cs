using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.History;
using ScreenMarker.Rendering.Wpf.Input;

namespace ScreenMarker.Rendering.Wpf.Diagnostics;

public sealed record OverlayDrawingDiagnostics(
    int ElementCount,
    int TotalPointCount,
    OverlayToolMode ToolMode,
    bool IsNotebookModeEnabled)
{
    public static OverlayDrawingDiagnostics From(
        DrawingCanvasState state,
        OverlayToolMode toolMode,
        bool isNotebookModeEnabled)
    {
        ArgumentNullException.ThrowIfNull(state);

        return new OverlayDrawingDiagnostics(
            state.Elements.Count,
            state.Elements.Sum(CountPoints),
            toolMode,
            isNotebookModeEnabled);
    }

    private static int CountPoints(IDrawingElement element)
    {
        return element switch
        {
            FreehandStrokeElement stroke => stroke.Points.Count,
            LineElement => 2,
            ArrowElement => 2,
            RectangleElement => 4,
            _ => 0,
        };
    }
}
