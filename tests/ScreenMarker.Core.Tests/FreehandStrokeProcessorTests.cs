using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.Tests;

public sealed class FreehandStrokeProcessorTests
{
    [Fact]
    public void FilterByMinimumDistance_RetainsFirstAndLastPoints()
    {
        var points = new[]
        {
            new CanvasPoint(0, 0),
            new CanvasPoint(0.1, 0),
            new CanvasPoint(10, 0),
        };

        var filtered = FreehandStrokeProcessor.FilterByMinimumDistance(points, minimumDistance: 1);

        Assert.Equal([points[0], points[2]], filtered);
    }

    [Fact]
    public void SmoothMovingAverage_IsDeterministicAndKeepsEndpoints()
    {
        var points = new[]
        {
            new CanvasPoint(0, 0),
            new CanvasPoint(10, 30),
            new CanvasPoint(20, 0),
        };

        var smoothed = FreehandStrokeProcessor.SmoothMovingAverage(points, strength: 0.5);

        Assert.Equal(points[0], smoothed[0]);
        Assert.Equal(points[^1], smoothed[^1]);
        Assert.Equal(new CanvasPoint(10, 20), smoothed[1]);
    }
}
