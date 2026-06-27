namespace ScreenMarker.Core.Drawing;

public static class ArrowheadGeometryCalculator
{
    private const double MinimumLineLength = 2;
    private const double WingAngleRadians = Math.PI / 7;

    public static ArrowheadGeometry Calculate(CanvasPoint start, CanvasPoint end, double thickness)
    {
        if (thickness <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(thickness), thickness, "Thickness must be positive.");
        }

        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var length = Math.Sqrt((dx * dx) + (dy * dy));
        if (length < MinimumLineLength)
        {
            return ArrowheadGeometry.Empty(end);
        }

        var directionX = dx / length;
        var directionY = dy / length;
        var arrowLength = Math.Clamp(thickness * 4.5, 10, 36);

        var left = RotateBack(end, directionX, directionY, arrowLength, WingAngleRadians);
        var right = RotateBack(end, directionX, directionY, arrowLength, -WingAngleRadians);

        return new ArrowheadGeometry(end, left, right, IsRenderable: true);
    }

    private static CanvasPoint RotateBack(CanvasPoint tip, double directionX, double directionY, double length, double angle)
    {
        var cos = Math.Cos(angle);
        var sin = Math.Sin(angle);
        var rotatedX = (directionX * cos) - (directionY * sin);
        var rotatedY = (directionX * sin) + (directionY * cos);

        return new CanvasPoint(tip.X - (rotatedX * length), tip.Y - (rotatedY * length));
    }
}
