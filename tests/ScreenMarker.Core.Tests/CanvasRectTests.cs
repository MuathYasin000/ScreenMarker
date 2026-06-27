using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.Tests;

public sealed class CanvasRectTests
{
    [Fact]
    public void FromPoints_NormalizesDraggedRectangle()
    {
        var rectangle = CanvasRect.FromPoints(new CanvasPoint(50, 40), new CanvasPoint(10, 5));

        Assert.Equal(new CanvasRect(10, 5, 40, 35), rectangle);
    }

    [Fact]
    public void Union_CombinesNonEmptyRectangles()
    {
        var first = new CanvasRect(0, 0, 10, 10);
        var second = new CanvasRect(5, -5, 10, 10);

        var union = first.Union(second);

        Assert.Equal(new CanvasRect(0, -5, 15, 15), union);
    }
}
