using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.Tests;

public sealed class ArrowheadGeometryCalculatorTests
{
    [Fact]
    public void Calculate_HorizontalArrow_PutsWingsBehindTip()
    {
        var arrow = ArrowheadGeometryCalculator.Calculate(new CanvasPoint(0, 0), new CanvasPoint(100, 0), thickness: 4);

        Assert.True(arrow.IsRenderable);
        Assert.True(arrow.LeftWing.X < arrow.Tip.X);
        Assert.True(arrow.RightWing.X < arrow.Tip.X);
    }

    [Fact]
    public void Calculate_VerticalArrow_PutsWingsAboveTipForDownwardArrow()
    {
        var arrow = ArrowheadGeometryCalculator.Calculate(new CanvasPoint(0, 0), new CanvasPoint(0, 100), thickness: 4);

        Assert.True(arrow.LeftWing.Y < arrow.Tip.Y);
        Assert.True(arrow.RightWing.Y < arrow.Tip.Y);
    }

    [Fact]
    public void Calculate_ReversedArrow_PutsWingsBehindTip()
    {
        var arrow = ArrowheadGeometryCalculator.Calculate(new CanvasPoint(100, 0), new CanvasPoint(0, 0), thickness: 4);

        Assert.True(arrow.LeftWing.X > arrow.Tip.X);
        Assert.True(arrow.RightWing.X > arrow.Tip.X);
    }

    [Fact]
    public void Calculate_DiagonalArrow_IsRenderable()
    {
        var arrow = ArrowheadGeometryCalculator.Calculate(new CanvasPoint(10, 10), new CanvasPoint(80, 70), thickness: 4);

        Assert.True(arrow.IsRenderable);
        Assert.NotEqual(arrow.LeftWing, arrow.RightWing);
    }

    [Fact]
    public void Calculate_ExtremelyShortArrow_IsNotRenderable()
    {
        var arrow = ArrowheadGeometryCalculator.Calculate(new CanvasPoint(0, 0), new CanvasPoint(0.1, 0.1), thickness: 4);

        Assert.False(arrow.IsRenderable);
        Assert.Equal(arrow.Tip, arrow.LeftWing);
        Assert.Equal(arrow.Tip, arrow.RightWing);
    }
}
