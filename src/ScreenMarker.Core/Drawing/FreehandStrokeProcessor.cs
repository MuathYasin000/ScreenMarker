namespace ScreenMarker.Core.Drawing;

public sealed class FreehandStrokeProcessor
{
    public IReadOnlyList<CanvasPoint> Process(
        IReadOnlyList<CanvasPoint> rawPoints,
        double minimumDistance,
        bool smoothingEnabled,
        double smoothingStrength)
    {
        ArgumentNullException.ThrowIfNull(rawPoints);

        if (minimumDistance < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumDistance), minimumDistance, "Minimum distance must be non-negative.");
        }

        if (smoothingStrength is < 0 or > 1 || double.IsNaN(smoothingStrength))
        {
            throw new ArgumentOutOfRangeException(nameof(smoothingStrength), smoothingStrength, "Smoothing strength must be between 0 and 1.");
        }

        var filtered = FilterByMinimumDistance(rawPoints, minimumDistance);
        return smoothingEnabled ? SmoothMovingAverage(filtered, smoothingStrength) : filtered;
    }

    public static IReadOnlyList<CanvasPoint> FilterByMinimumDistance(IReadOnlyList<CanvasPoint> points, double minimumDistance)
    {
        ArgumentNullException.ThrowIfNull(points);

        if (points.Count <= 1 || minimumDistance <= 0)
        {
            return points.ToArray();
        }

        var filtered = new List<CanvasPoint> { points[0] };
        var lastAccepted = points[0];

        for (var i = 1; i < points.Count - 1; i++)
        {
            var point = points[i];
            if (lastAccepted.DistanceTo(point) >= minimumDistance)
            {
                filtered.Add(point);
                lastAccepted = point;
            }
        }

        if (filtered[^1] != points[^1])
        {
            filtered.Add(points[^1]);
        }

        return filtered;
    }

    public static IReadOnlyList<CanvasPoint> SmoothMovingAverage(IReadOnlyList<CanvasPoint> points, double strength)
    {
        ArgumentNullException.ThrowIfNull(points);

        if (points.Count <= 2 || strength <= 0)
        {
            return points.ToArray();
        }

        var smoothed = new CanvasPoint[points.Count];
        smoothed[0] = points[0];
        smoothed[^1] = points[^1];

        for (var i = 1; i < points.Count - 1; i++)
        {
            var previous = points[i - 1];
            var current = points[i];
            var next = points[i + 1];
            var average = new CanvasPoint(
                (previous.X + current.X + next.X) / 3,
                (previous.Y + current.Y + next.Y) / 3);

            smoothed[i] = new CanvasPoint(
                current.X + ((average.X - current.X) * strength),
                current.Y + ((average.Y - current.Y) * strength));
        }

        return smoothed;
    }
}
