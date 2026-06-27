namespace ScreenMarker.Core.Drawing;

public readonly record struct CanvasPoint(double X, double Y)
{
    public double DistanceTo(CanvasPoint other)
    {
        var dx = X - other.X;
        var dy = Y - other.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }
}
