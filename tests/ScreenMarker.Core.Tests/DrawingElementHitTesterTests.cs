using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.Tests;

public sealed class DrawingElementHitTesterTests
{
    [Fact]
    public void HitTest_DetectsPointNearFreehandStrokeSegment()
    {
        var stroke = new FreehandStrokeElement(
            Guid.NewGuid(),
            [new CanvasPoint(0, 0), new CanvasPoint(20, 0)],
            DrawingStyle.Default,
            new DrawingElementMetadata(DateTimeOffset.UnixEpoch));

        Assert.True(DrawingElementHitTester.HitTest(stroke, new CanvasPoint(10, 3), radius: 2));
        Assert.False(DrawingElementHitTester.HitTest(stroke, new CanvasPoint(10, 20), radius: 2));
    }

    [Fact]
    public void HitTest_DetectsPointNearLine()
    {
        var line = new LineElement(
            Guid.NewGuid(),
            new CanvasPoint(0, 0),
            new CanvasPoint(20, 0),
            DrawingStyle.Default,
            new DrawingElementMetadata(DateTimeOffset.UnixEpoch));

        Assert.True(DrawingElementHitTester.HitTest(line, new CanvasPoint(10, 3), radius: 2));
        Assert.False(DrawingElementHitTester.HitTest(line, new CanvasPoint(10, 20), radius: 2));
    }

    [Fact]
    public void HitTest_DetectsRectangleEdgeButNotUnfilledInterior()
    {
        var rectangle = new RectangleElement(
            Guid.NewGuid(),
            new CanvasRect(0, 0, 20, 20),
            DrawingStyle.Default,
            fill: null,
            new DrawingElementMetadata(DateTimeOffset.UnixEpoch));

        Assert.True(DrawingElementHitTester.HitTest(rectangle, new CanvasPoint(10, 1), radius: 2));
        Assert.False(DrawingElementHitTester.HitTest(rectangle, new CanvasPoint(10, 10), radius: 2));
    }
}
