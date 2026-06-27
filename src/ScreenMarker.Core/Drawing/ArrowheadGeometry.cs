namespace ScreenMarker.Core.Drawing;

public sealed record ArrowheadGeometry(CanvasPoint Tip, CanvasPoint LeftWing, CanvasPoint RightWing, bool IsRenderable)
{
    public static ArrowheadGeometry Empty(CanvasPoint tip)
    {
        return new ArrowheadGeometry(tip, tip, tip, IsRenderable: false);
    }
}
