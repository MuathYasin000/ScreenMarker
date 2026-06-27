namespace ScreenMarker.Core.Drawing;

public sealed record FreehandStrokeElement : DrawingElement
{
    public FreehandStrokeElement(
        Guid id,
        IReadOnlyList<CanvasPoint> points,
        DrawingStyle style,
        DrawingElementMetadata metadata)
        : base(id, style, CanvasRect.FromPoints(points).Inflate(style.Thickness / 2), metadata)
    {
        ArgumentNullException.ThrowIfNull(points);
        style.Validate();

        if (points.Count == 0)
        {
            throw new ArgumentException("A freehand stroke requires at least one point.", nameof(points));
        }

        Points = points.ToArray();
    }

    public override DrawingElementKind Kind => DrawingElementKind.FreehandStroke;

    public IReadOnlyList<CanvasPoint> Points { get; }
}
