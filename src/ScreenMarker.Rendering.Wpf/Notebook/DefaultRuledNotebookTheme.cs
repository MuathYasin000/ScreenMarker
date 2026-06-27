using System.Windows;
using System.Windows.Media;

namespace ScreenMarker.Rendering.Wpf.Notebook;

public sealed class DefaultRuledNotebookTheme : INotebookTheme
{
    private const double FirstRuleOffset = 48;
    private readonly Brush _paperBrush;
    private readonly Brush _textureBrush;
    private readonly Pen _rulePen;
    private readonly Pen _marginPen;

    public DefaultRuledNotebookTheme()
    {
        _paperBrush = CreateFrozenBrush(Color.FromRgb(250, 250, 247));
        _rulePen = CreateFrozenPen(Color.FromArgb(95, 93, 149, 214), thickness: 1);
        _marginPen = CreateFrozenPen(Color.FromArgb(140, 205, 78, 78), thickness: 1.35);
        _textureBrush = CreateTextureBrush();
    }

    public NotebookThemeDescriptor Descriptor { get; } = new(
        "ruled",
        "Ruled Notebook",
        ruleSpacing: 32,
        marginOffset: 72);

    public void Draw(DrawingContext context, Size size)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (size.Width <= 0 || size.Height <= 0 || !double.IsFinite(size.Width) || !double.IsFinite(size.Height))
        {
            return;
        }

        var page = new Rect(0, 0, size.Width, size.Height);
        context.DrawRectangle(_paperBrush, null, page);
        context.DrawRectangle(_textureBrush, null, page);

        DrawRules(context, size);
        DrawMargin(context, size);
    }

    private void DrawRules(DrawingContext context, Size size)
    {
        for (var y = FirstRuleOffset; y <= size.Height; y += Descriptor.RuleSpacing)
        {
            var alignedY = Math.Round(y) + 0.5;
            context.DrawLine(_rulePen, new Point(0, alignedY), new Point(size.Width, alignedY));
        }
    }

    private void DrawMargin(DrawingContext context, Size size)
    {
        if (Descriptor.MarginOffset > size.Width)
        {
            return;
        }

        var alignedX = Math.Round(Descriptor.MarginOffset) + 0.5;
        context.DrawLine(_marginPen, new Point(alignedX, 0), new Point(alignedX, size.Height));
    }

    private static Brush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Pen CreateFrozenPen(Color color, double thickness)
    {
        var brush = CreateFrozenBrush(color);
        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }

    private static Brush CreateTextureBrush()
    {
        var speckBrush = CreateFrozenBrush(Color.FromArgb(16, 90, 84, 72));
        var fiberPen = CreateFrozenPen(Color.FromArgb(12, 90, 84, 72), thickness: 0.75);
        var drawing = new DrawingGroup();

        using (var context = drawing.Open())
        {
            context.DrawEllipse(speckBrush, null, new Point(14, 18), 0.65, 0.65);
            context.DrawEllipse(speckBrush, null, new Point(61, 31), 0.45, 0.45);
            context.DrawEllipse(speckBrush, null, new Point(38, 72), 0.55, 0.55);
            context.DrawLine(fiberPen, new Point(21, 46), new Point(29, 44));
            context.DrawLine(fiberPen, new Point(71, 79), new Point(82, 81));
        }

        drawing.Freeze();

        var brush = new DrawingBrush(drawing)
        {
            TileMode = TileMode.Tile,
            Viewport = new Rect(0, 0, 96, 96),
            ViewportUnits = BrushMappingMode.Absolute,
            Stretch = Stretch.None,
        };

        brush.Freeze();
        return brush;
    }
}
