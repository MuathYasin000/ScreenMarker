using System.Windows;
using System.Windows.Media;
using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Rendering.Wpf.Rendering;

public sealed class WpfDrawingElementRenderer
{
    private readonly object _resourceCacheLock = new();
    private readonly Dictionary<PenCacheKey, Pen> _penCache = [];
    private readonly Dictionary<BrushCacheKey, Brush> _brushCache = [];

    public DrawingVisual Render(IDrawingElement element, double originX, double originY)
    {
        ArgumentNullException.ThrowIfNull(element);

        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        Draw(context, element, originX, originY);
        return visual;
    }

    public DrawingVisual RenderBatch(IReadOnlyList<IDrawingElement> elements, int startIndex, int count, double originX, double originY)
    {
        ArgumentNullException.ThrowIfNull(elements);

        if (startIndex < 0 || startIndex > elements.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(startIndex), startIndex, "Start index must be inside the element list.");
        }

        if (count < 0 || startIndex + count > elements.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "Count must fit inside the element list.");
        }

        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        for (var i = startIndex; i < startIndex + count; i++)
        {
            Draw(context, elements[i], originX, originY);
        }

        return visual;
    }

    public void Draw(DrawingContext context, IDrawingElement element, double originX, double originY)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(element);

        switch (element)
        {
            case FreehandStrokeElement stroke:
                DrawPolyline(context, stroke.Points, stroke.Style, originX, originY);
                break;
            case LineElement line:
                DrawLine(context, line.Start, line.End, line.Style, originX, originY);
                break;
            case ArrowElement arrow:
                DrawArrow(context, arrow.Start, arrow.End, arrow.Style, originX, originY);
                break;
            case RectangleElement rectangle:
                DrawRectangle(context, rectangle.Rectangle, rectangle.Style, rectangle.Fill, originX, originY);
                break;
        }
    }

    public DrawingVisual RenderStrokePreview(IReadOnlyList<CanvasPoint> points, DrawingStyle style, double originX, double originY)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(style);

        return RenderPolyline(points, style, originX, originY);
    }

    public void DrawStrokePreview(DrawingContext context, IReadOnlyList<CanvasPoint> points, DrawingStyle style, double originX, double originY)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(style);

        DrawPolyline(context, points, style, originX, originY);
    }

    public DrawingVisual RenderStrokePreviewSegment(
        IReadOnlyList<CanvasPoint> points,
        int startIndex,
        int count,
        DrawingStyle style,
        double originX,
        double originY)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(style);

        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        DrawStrokePreviewSegment(context, points, startIndex, count, style, originX, originY);
        return visual;
    }

    public void DrawStrokePreviewSegment(
        DrawingContext context,
        IReadOnlyList<CanvasPoint> points,
        int startIndex,
        int count,
        DrawingStyle style,
        double originX,
        double originY)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(style);

        DrawPolyline(context, points, startIndex, count, style, originX, originY);
    }

    public DrawingVisual RenderShapePreview(IDrawingElement element, double originX, double originY)
    {
        return Render(element, originX, originY);
    }

    public void DrawShapePreview(DrawingContext context, IDrawingElement element, double originX, double originY)
    {
        Draw(context, element, originX, originY);
    }

    private DrawingVisual RenderPolyline(IReadOnlyList<CanvasPoint> points, DrawingStyle style, double originX, double originY)
    {
        var visual = new DrawingVisual();

        using var context = visual.RenderOpen();
        DrawPolyline(context, points, style, originX, originY);
        return visual;
    }

    private void DrawPolyline(DrawingContext context, IReadOnlyList<CanvasPoint> points, DrawingStyle style, double originX, double originY)
    {
        DrawPolyline(context, points, startIndex: 0, points.Count, style, originX, originY);
    }

    private void DrawPolyline(
        DrawingContext context,
        IReadOnlyList<CanvasPoint> points,
        int startIndex,
        int count,
        DrawingStyle style,
        double originX,
        double originY)
    {
        ValidatePointRange(points, startIndex, count);

        if (count == 0)
        {
            return;
        }

        var pen = CreatePen(style, roundCaps: true);
        if (count == 1)
        {
            var point = ToPoint(points[startIndex], originX, originY);
            context.DrawEllipse(pen.Brush, null, point, style.Thickness / 2, style.Thickness / 2);
            return;
        }

        var geometry = CreateGeometry(points, startIndex, count, originX, originY);
        context.DrawGeometry(null, pen, geometry);
    }

    private void DrawLine(DrawingContext context, CanvasPoint start, CanvasPoint end, DrawingStyle style, double originX, double originY)
    {
        var pen = CreatePen(style, roundCaps: true);
        context.DrawLine(pen, ToPoint(start, originX, originY), ToPoint(end, originX, originY));
    }

    private void DrawArrow(DrawingContext context, CanvasPoint start, CanvasPoint end, DrawingStyle style, double originX, double originY)
    {
        var pen = CreatePen(style, roundCaps: true);
        var arrowhead = ArrowheadGeometryCalculator.Calculate(start, end, style.Thickness);

        context.DrawLine(pen, ToPoint(start, originX, originY), ToPoint(end, originX, originY));

        if (arrowhead.IsRenderable)
        {
            context.DrawLine(pen, ToPoint(arrowhead.Tip, originX, originY), ToPoint(arrowhead.LeftWing, originX, originY));
            context.DrawLine(pen, ToPoint(arrowhead.Tip, originX, originY), ToPoint(arrowhead.RightWing, originX, originY));
        }
    }

    private void DrawRectangle(DrawingContext context, CanvasRect rectangle, DrawingStyle style, ColorRgba? fill, double originX, double originY)
    {
        var pen = CreatePen(style, roundCaps: false);
        var fillBrush = fill is { } fillColor ? CreateBrush(fillColor, style.Opacity) : null;

        context.DrawRectangle(
            fillBrush,
            pen,
            new Rect(rectangle.X - originX, rectangle.Y - originY, rectangle.Width, rectangle.Height));
    }

    private static StreamGeometry CreateGeometry(IReadOnlyList<CanvasPoint> points, int startIndex, int count, double originX, double originY)
    {
        var geometry = new StreamGeometry();

        using (var context = geometry.Open())
        {
            var first = ToPoint(points[startIndex], originX, originY);
            context.BeginFigure(first, isFilled: false, isClosed: false);

            if (count > 1)
            {
                var endIndex = startIndex + count;
                for (var i = startIndex + 1; i < endIndex; i++)
                {
                    context.LineTo(ToPoint(points[i], originX, originY), isStroked: true, isSmoothJoin: true);
                }
            }
        }

        geometry.Freeze();
        return geometry;
    }

    private static void ValidatePointRange(IReadOnlyList<CanvasPoint> points, int startIndex, int count)
    {
        if (startIndex < 0 || startIndex > points.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(startIndex), startIndex, "Start index must be inside the point list.");
        }

        if (count < 0 || startIndex + count > points.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(count), count, "Count must fit inside the point list.");
        }
    }

    private Pen CreatePen(DrawingStyle style, bool roundCaps)
    {
        var key = new PenCacheKey(style.Color, style.Thickness, style.Opacity, roundCaps);
        lock (_resourceCacheLock)
        {
            if (_penCache.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }

        var pen = new Pen(CreateBrush(style.Color, style.Opacity), style.Thickness)
        {
            StartLineCap = roundCaps ? PenLineCap.Round : PenLineCap.Square,
            EndLineCap = roundCaps ? PenLineCap.Round : PenLineCap.Square,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();

        lock (_resourceCacheLock)
        {
            if (_penCache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            _penCache[key] = pen;
            return pen;
        }
    }

    private Brush CreateBrush(ColorRgba color, double opacity)
    {
        var key = new BrushCacheKey(color, opacity);
        lock (_resourceCacheLock)
        {
            if (_brushCache.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }

        var brush = new SolidColorBrush(ToWpfColor(color, opacity));
        brush.Freeze();

        lock (_resourceCacheLock)
        {
            if (_brushCache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            _brushCache[key] = brush;
            return brush;
        }
    }

    private static Point ToPoint(CanvasPoint point, double originX, double originY)
    {
        return new Point(point.X - originX, point.Y - originY);
    }

    private static Color ToWpfColor(ColorRgba color, double opacity)
    {
        var alpha = (byte)Math.Clamp(color.A * opacity, 0, 255);
        return Color.FromArgb(alpha, color.R, color.G, color.B);
    }

    private readonly record struct PenCacheKey(ColorRgba Color, double Thickness, double Opacity, bool RoundCaps);

    private readonly record struct BrushCacheKey(ColorRgba Color, double Opacity);
}
