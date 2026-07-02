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

    [Fact]
    public void Contains_UsesNormalizedBounds()
    {
        var rectangle = new CanvasRect(10, 10, -10, -10);

        Assert.True(rectangle.Contains(new CanvasPoint(5, 5)));
        Assert.False(rectangle.Contains(new CanvasPoint(15, 5)));
    }

    [Fact]
    public void Intersects_UsesNormalizedBounds()
    {
        var first = new CanvasRect(10, 10, -10, -10);
        var second = new CanvasRect(5, 5, 10, 10);
        var third = new CanvasRect(20, 20, 5, 5);

        Assert.True(first.Intersects(second));
        Assert.False(first.Intersects(third));
    }
}
