using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.History;

public sealed class ClearCanvasCommand : IDrawingCommand
{
    public ClearCanvasCommand(IEnumerable<IDrawingElement> elementsToRestore)
    {
        ArgumentNullException.ThrowIfNull(elementsToRestore);
        ElementsToRestore = elementsToRestore.ToArray();
    }

    public IReadOnlyList<IDrawingElement> ElementsToRestore { get; }

    public string Description => "Clear canvas";

    public static ClearCanvasCommand FromState(DrawingCanvasState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return new ClearCanvasCommand(state.Elements);
    }

    public DrawingCanvasState Execute(DrawingCanvasState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Clear();
    }

    public DrawingCanvasState Undo(DrawingCanvasState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.AddRange(ElementsToRestore);
    }
}
