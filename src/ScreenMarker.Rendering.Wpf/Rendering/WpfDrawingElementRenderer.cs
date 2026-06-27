using System.Windows;
using System.Windows.Media;
using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Rendering.Wpf.Rendering;

public sealed class WpfDrawingElementRenderer
{
    public DrawingVisual Render(IDrawingElement element, double originX, double originY)
    {
        ArgumentNullException.ThrowIfNull(element);

        return element switch
        {
            FreehandStrokeElement stroke => RenderStroke(stroke, originX, originY),
            LineElement line => RenderLine(line.Start, line.End, line.Style, originX, originY),
            ArrowElement arrow => RenderArrow(arrow.Start, arrow.End, arrow.Style, originX, originY),
            RectangleElement rectangle => RenderRectangle(rectangle.Rectangle, rectangle.Style, rectangle.Fill, originX, originY),
            _ => new DrawingVisual(),
        };
    }

    public DrawingVisual RenderStrokePreview(IReadOnlyList<CanvasPoint> points, DrawingStyle style, double originX, double originY)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(style);

        return RenderPolyline(points, style, originX, originY);
    }

    public DrawingVisual RenderShapePreview(IDrawingElement element, double originX, double originY)
    {
        return Render(element, originX, originY);
    }

    private static DrawingVisual RenderStroke(FreehandStrokeElement stroke, double originX, double originY)
    {
        return RenderPolyline(stroke.Points, stroke.Style, originX, originY);
    }

    private static DrawingVisual RenderPolyline(IReadOnlyList<CanvasPoint> points, DrawingStyle style, double originX, double originY)
    {
        var visual = new DrawingVisual();
        if (points.Count == 0)
        {
            return visual;
        }

        var geometry = CreateGeometry(points, originX, originY);
        var pen = CreatePen(style, roundCaps: true);

        using var context = visual.RenderOpen();
        context.DrawGeometry(null, pen, geometry);
        return visual;
    }

    private static DrawingVisual RenderLine(CanvasPoint start, CanvasPoint end, DrawingStyle style, double originX, double originY)
    {
        var visual = new DrawingVisual();
        var pen = CreatePen(style, roundCaps: true);

        using var context = visual.RenderOpen();
        context.DrawLine(pen, ToPoint(start, originX, originY), ToPoint(end, originX, originY));
        return visual;
    }

    private static DrawingVisual RenderArrow(CanvasPoint start, CanvasPoint end, DrawingStyle style, double originX, double originY)
    {
        var visual = new DrawingVisual();
        var pen = CreatePen(style, roundCaps: true);
        var arrowhead = ArrowheadGeometryCalculator.Calculate(start, end, style.Thickness);

        using var context = visual.RenderOpen();
        context.DrawLine(pen, ToPoint(start, originX, originY), ToPoint(end, originX, originY));

        if (arrowhead.IsRenderable)
        {
            context.DrawLine(pen, ToPoint(arrowhead.Tip, originX, originY), ToPoint(arrowhead.LeftWing, originX, originY));
            context.DrawLine(pen, ToPoint(arrowhead.Tip, originX, originY), ToPoint(arrowhead.RightWing, originX, originY));
        }

        return visual;
    }

    private static DrawingVisual RenderRectangle(CanvasRect rectangle, DrawingStyle style, ColorRgba? fill, double originX, double originY)
    {
        var visual = new DrawingVisual();
        var pen = CreatePen(style, roundCaps: false);
        Brush? fillBrush = null;

        if (fill is { } fillColor)
        {
            fillBrush = new SolidColorBrush(ToWpfColor(fillColor, style.Opacity));
            fillBrush.Freeze();
        }

        using var context = visual.RenderOpen();
        context.DrawRectangle(
            fillBrush,
            pen,
            new Rect(rectangle.X - originX, rectangle.Y - originY, rectangle.Width, rectangle.Height));
        return visual;
    }

    private static StreamGeometry CreateGeometry(IReadOnlyList<CanvasPoint> points, double originX, double originY)
    {
        var geometry = new StreamGeometry();

        using (var context = geometry.Open())
        {
            var first = ToPoint(points[0], originX, originY);
            context.BeginFigure(first, isFilled: false, isClosed: false);

            if (points.Count > 1)
            {
                context.PolyLineTo(points.Skip(1).Select(point => ToPoint(point, originX, originY)).ToArray(), isStroked: true, isSmoothJoin: true);
            }
        }

        geometry.Freeze();
        return geometry;
    }

    private static Pen CreatePen(DrawingStyle style, bool roundCaps)
    {
        var brush = new SolidColorBrush(ToWpfColor(style.Color, style.Opacity));
        brush.Freeze();

        var pen = new Pen(brush, style.Thickness)
        {
            StartLineCap = roundCaps ? PenLineCap.Round : PenLineCap.Square,
            EndLineCap = roundCaps ? PenLineCap.Round : PenLineCap.Square,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();
        return pen;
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
}
