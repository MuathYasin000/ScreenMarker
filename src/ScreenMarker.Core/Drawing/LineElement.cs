namespace ScreenMarker.Core.Drawing;

public sealed record LineElement : DrawingElement
{
    public LineElement(
        Guid id,
        CanvasPoint start,
        CanvasPoint end,
        DrawingStyle style,
        DrawingElementMetadata metadata)
        : base(id, style, BoundsForSegment(start, end, style.Thickness), metadata)
    {
        style.Validate();
        Start = start;
        End = end;
    }

    public override DrawingElementKind Kind => DrawingElementKind.Line;

    public CanvasPoint Start { get; }

    public CanvasPoint End { get; }
}
