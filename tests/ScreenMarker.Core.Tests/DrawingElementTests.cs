using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.Tests;

public sealed class DrawingElementTests
{
    [Fact]
    public void RectangleElement_StoresNormalizedRectangle()
    {
        var element = new RectangleElement(
            Guid.NewGuid(),
            new CanvasRect(20, 20, -10, -5),
            DrawingStyle.Default,
            fill: null,
            new DrawingElementMetadata(DateTimeOffset.UnixEpoch));

        Assert.Equal(new CanvasRect(10, 15, 10, 5), element.Rectangle);
        Assert.Equal(DrawingElementKind.Rectangle, element.Kind);
    }

    [Fact]
    public void FreehandStrokeElement_CopiesPointCollection()
    {
        var points = new List<CanvasPoint> { new(0, 0), new(10, 10) };

        var element = new FreehandStrokeElement(
            Guid.NewGuid(),
            points,
            DrawingStyle.Default,
            new DrawingElementMetadata(DateTimeOffset.UnixEpoch));
        points.Add(new CanvasPoint(20, 20));

        Assert.Equal(2, element.Points.Count);
    }
}
