namespace ScreenMarker.Core.Drawing;

public sealed record DrawingElementMetadata(DateTimeOffset CreatedAt)
{
    public static DrawingElementMetadata CreateNow(TimeProvider? timeProvider = null)
    {
        return new DrawingElementMetadata((timeProvider ?? TimeProvider.System).GetUtcNow());
    }
}
