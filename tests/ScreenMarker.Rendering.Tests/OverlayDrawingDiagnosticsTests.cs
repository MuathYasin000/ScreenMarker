using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.History;
using ScreenMarker.Rendering.Wpf.Diagnostics;
using ScreenMarker.Rendering.Wpf.Input;

namespace ScreenMarker.Rendering.Tests;

public sealed class OverlayDrawingDiagnosticsTests
{
    [Fact]
    public void From_CountsMixedDrawingElements()
    {
        var state = new DrawingCanvasState(
        [
            new FreehandStrokeElement(
                Guid.NewGuid(),
                [new CanvasPoint(0, 0), new CanvasPoint(1, 1), new CanvasPoint(2, 1)],
                DrawingStyle.Default,
                new DrawingElementMetadata(DateTimeOffset.UnixEpoch)),
            new LineElement(
                Guid.NewGuid(),
                new CanvasPoint(10, 10),
                new CanvasPoint(20, 20),
                DrawingStyle.Default,
                new DrawingElementMetadata(DateTimeOffset.UnixEpoch)),
            new ArrowElement(
                Guid.NewGuid(),
                new CanvasPoint(20, 20),
                new CanvasPoint(30, 30),
                DrawingStyle.Default,
                new DrawingElementMetadata(DateTimeOffset.UnixEpoch)),
            new RectangleElement(
                Guid.NewGuid(),
                new CanvasRect(0, 0, 10, 20),
                DrawingStyle.Default,
                fill: null,
                new DrawingElementMetadata(DateTimeOffset.UnixEpoch)),
        ]);

        var diagnostics = OverlayDrawingDiagnostics.From(
            state,
            OverlayToolMode.Rectangle,
            isNotebookModeEnabled: true);

        Assert.Equal(4, diagnostics.ElementCount);
        Assert.Equal(11, diagnostics.TotalPointCount);
        Assert.Equal(OverlayToolMode.Rectangle, diagnostics.ToolMode);
        Assert.True(diagnostics.IsNotebookModeEnabled);
    }

    [Fact]
    public void From_CountsLargeDrawingStateWithoutRendering()
    {
        const int elementCount = 5_000;
        var elements = Enumerable.Range(0, elementCount)
            .Select(index => new LineElement(
                Guid.NewGuid(),
                new CanvasPoint(index, index),
                new CanvasPoint(index + 1, index + 1),
                DrawingStyle.Default,
                new DrawingElementMetadata(DateTimeOffset.UnixEpoch)));
        var state = new DrawingCanvasState(elements);

        var diagnostics = OverlayDrawingDiagnostics.From(
            state,
            OverlayToolMode.Idle,
            isNotebookModeEnabled: false);

        Assert.Equal(elementCount, diagnostics.ElementCount);
        Assert.Equal(elementCount * 2, diagnostics.TotalPointCount);
    }
}
