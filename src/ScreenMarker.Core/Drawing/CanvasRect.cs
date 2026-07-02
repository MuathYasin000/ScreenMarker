namespace ScreenMarker.Core.Drawing;

public readonly record struct CanvasRect(double X, double Y, double Width, double Height)
{
    public double Left => X;

    public double Top => Y;

    public double Right => X + Width;

    public double Bottom => Y + Height;

    public bool IsEmpty => Width <= 0 || Height <= 0;

    public static CanvasRect Empty { get; } = new(0, 0, 0, 0);

    public static CanvasRect FromPoints(CanvasPoint first, CanvasPoint second)
    {
        var left = Math.Min(first.X, second.X);
        var top = Math.Min(first.Y, second.Y);
        var right = Math.Max(first.X, second.X);
        var bottom = Math.Max(first.Y, second.Y);
        return new CanvasRect(left, top, right - left, bottom - top);
    }

    public static CanvasRect FromPoints(IEnumerable<CanvasPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);

        using var enumerator = points.GetEnumerator();
        if (!enumerator.MoveNext())
        {
            return Empty;
        }

        var minX = enumerator.Current.X;
        var maxX = enumerator.Current.X;
        var minY = enumerator.Current.Y;
        var maxY = enumerator.Current.Y;

        while (enumerator.MoveNext())
        {
            var point = enumerator.Current;
            minX = Math.Min(minX, point.X);
            maxX = Math.Max(maxX, point.X);
            minY = Math.Min(minY, point.Y);
            maxY = Math.Max(maxY, point.Y);
        }

        return new CanvasRect(minX, minY, maxX - minX, maxY - minY);
    }

    public CanvasRect Normalize()
    {
        var left = Math.Min(Left, Right);
        var top = Math.Min(Top, Bottom);
        var right = Math.Max(Left, Right);
        var bottom = Math.Max(Top, Bottom);
        return new CanvasRect(left, top, right - left, bottom - top);
    }

    public CanvasRect Inflate(double amount)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Inflation amount must be non-negative.");
        }

        return new CanvasRect(X - amount, Y - amount, Width + (amount * 2), Height + (amount * 2));
    }

    public bool Contains(CanvasPoint point)
    {
        var normalized = Normalize();
        if (normalized.IsEmpty)
        {
            return false;
        }

        return point.X >= normalized.Left
            && point.X <= normalized.Right
            && point.Y >= normalized.Top
            && point.Y <= normalized.Bottom;
    }

    public bool Intersects(CanvasRect other)
    {
        var first = Normalize();
        var second = other.Normalize();
        if (first.IsEmpty || second.IsEmpty)
        {
            return false;
        }

        return first.Left <= second.Right
            && first.Right >= second.Left
            && first.Top <= second.Bottom
            && first.Bottom >= second.Top;
    }

    public CanvasRect Union(CanvasRect other)
    {
        if (IsEmpty)
        {
            return other;
        }

        if (other.IsEmpty)
        {
            return this;
        }

        var left = Math.Min(Left, other.Left);
        var top = Math.Min(Top, other.Top);
        var right = Math.Max(Right, other.Right);
        var bottom = Math.Max(Bottom, other.Bottom);

        return new CanvasRect(left, top, right - left, bottom - top);
    }
}
