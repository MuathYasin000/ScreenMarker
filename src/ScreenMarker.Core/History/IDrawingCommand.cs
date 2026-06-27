namespace ScreenMarker.Core.History;

public interface IDrawingCommand
{
    string Description { get; }

    DrawingCanvasState Execute(DrawingCanvasState state);

    DrawingCanvasState Undo(DrawingCanvasState state);
}
