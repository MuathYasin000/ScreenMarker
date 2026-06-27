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
            _ => new DrawingVisual(),
        };
    }

    public DrawingVisual RenderStrokePreview(IReadOnlyList<CanvasPoint> points, DrawingStyle style, double originX, double originY)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(style);

        return RenderPolyline(points, style, originX, originY);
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
        var brush = new SolidColorBrush(ToWpfColor(style.Color, style.Opacity));
        brush.Freeze();

        var pen = new Pen(brush, style.Thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();

        using var context = visual.RenderOpen();
        context.DrawGeometry(null, pen, geometry);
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
