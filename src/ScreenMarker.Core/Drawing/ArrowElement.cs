namespace ScreenMarker.Core.Drawing;

public sealed record ArrowElement : DrawingElement
{
    public ArrowElement(
        Guid id,
        CanvasPoint start,
        CanvasPoint end,
        DrawingStyle style,
        DrawingElementMetadata metadata)
        : base(id, style, BoundsForSegment(start, end, style.Thickness * 4), metadata)
    {
        style.Validate();
        Start = start;
        End = end;
    }

    public override DrawingElementKind Kind => DrawingElementKind.Arrow;

    public CanvasPoint Start { get; }

    public CanvasPoint End { get; }
}
