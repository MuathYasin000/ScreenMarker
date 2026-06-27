namespace ScreenMarker.Core.Drawing;

public interface IDrawingElement
{
    Guid Id { get; }

    DrawingElementKind Kind { get; }

    DrawingStyle Style { get; }

    CanvasRect Bounds { get; }

    DrawingElementMetadata Metadata { get; }
}
