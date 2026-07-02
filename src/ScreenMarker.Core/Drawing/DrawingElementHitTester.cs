namespace ScreenMarker.Core.Drawing;

public static class DrawingElementHitTester
{
    public static bool HitTest(IDrawingElement element, CanvasPoint point, double radius)
    {
        ArgumentNullException.ThrowIfNull(element);

        if (radius < 0 || double.IsNaN(radius) || double.IsInfinity(radius))
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "Hit-test radius must be a finite non-negative value.");
        }

        if (!element.Bounds.Inflate(radius).Contains(point))
        {
            return false;
        }

        var threshold = radius + (element.Style.Thickness / 2);
        return element switch
        {
            FreehandStrokeElement stroke => IsNearPolyline(stroke.Points, point, threshold),
            LineElement line => DistanceToSegment(point, line.Start, line.End) <= threshold,
            ArrowElement arrow => DistanceToSegment(point, arrow.Start, arrow.End) <= threshold,
            RectangleElement rectangle => IsNearRectangle(rectangle, point, threshold),
            _ => element.Bounds.Contains(point),
        };
    }

    private static bool IsNearPolyline(IReadOnlyList<CanvasPoint> points, CanvasPoint point, double threshold)
    {
        if (points.Count == 0)
        {
            return false;
        }

        if (points.Count == 1)
        {
            return point.DistanceTo(points[0]) <= threshold;
        }

        for (var i = 1; i < points.Count; i++)
        {
            if (DistanceToSegment(point, points[i - 1], points[i]) <= threshold)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsNearRectangle(RectangleElement element, CanvasPoint point, double threshold)
    {
        var rectangle = element.Rectangle;
        if (element.Fill is not null && rectangle.Contains(point))
        {
            return true;
        }

        var topLeft = new CanvasPoint(rectangle.Left, rectangle.Top);
        var topRight = new CanvasPoint(rectangle.Right, rectangle.Top);
        var bottomRight = new CanvasPoint(rectangle.Right, rectangle.Bottom);
        var bottomLeft = new CanvasPoint(rectangle.Left, rectangle.Bottom);

        return DistanceToSegment(point, topLeft, topRight) <= threshold
            || DistanceToSegment(point, topRight, bottomRight) <= threshold
            || DistanceToSegment(point, bottomRight, bottomLeft) <= threshold
            || DistanceToSegment(point, bottomLeft, topLeft) <= threshold;
    }

    private static double DistanceToSegment(CanvasPoint point, CanvasPoint start, CanvasPoint end)
    {
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        var lengthSquared = (dx * dx) + (dy * dy);
        if (lengthSquared <= double.Epsilon)
        {
            return point.DistanceTo(start);
        }

        var projection = (((point.X - start.X) * dx) + ((point.Y - start.Y) * dy)) / lengthSquared;
        var clamped = Math.Clamp(projection, 0, 1);
        var closest = new CanvasPoint(start.X + (clamped * dx), start.Y + (clamped * dy));
        return point.DistanceTo(closest);
    }
}
