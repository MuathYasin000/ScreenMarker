namespace ScreenMarker.Core.Drawing;

public sealed record RectangleElement : DrawingElement
{
    public RectangleElement(
        Guid id,
        CanvasRect rectangle,
        DrawingStyle strokeStyle,
        ColorRgba? fill,
        DrawingElementMetadata metadata)
        : base(id, strokeStyle, rectangle.Normalize().Inflate(strokeStyle.Thickness / 2), metadata)
    {
        strokeStyle.Validate();
        Rectangle = rectangle.Normalize();
        Fill = fill;
    }

    public override DrawingElementKind Kind => DrawingElementKind.Rectangle;

    public CanvasRect Rectangle { get; }

    public ColorRgba? Fill { get; }
}
