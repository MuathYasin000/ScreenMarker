namespace ScreenMarker.Core.Drawing;

public abstract record DrawingElement(
    Guid Id,
    DrawingStyle Style,
    CanvasRect Bounds,
    DrawingElementMetadata Metadata) : IDrawingElement
{
    public abstract DrawingElementKind Kind { get; }

    protected static CanvasRect BoundsForSegment(CanvasPoint start, CanvasPoint end, double thickness)
    {
        return CanvasRect.FromPoints(start, end).Inflate(thickness / 2);
    }
}
