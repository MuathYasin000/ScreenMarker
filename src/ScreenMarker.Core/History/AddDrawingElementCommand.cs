using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.History;

public sealed class AddDrawingElementCommand : IDrawingCommand
{
    public AddDrawingElementCommand(IDrawingElement element)
    {
        Element = element ?? throw new ArgumentNullException(nameof(element));
    }

    public IDrawingElement Element { get; }

    public string Description => $"Add {Element.Kind}";

    public DrawingCanvasState Execute(DrawingCanvasState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Add(Element);
    }

    public DrawingCanvasState Undo(DrawingCanvasState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.Remove(Element.Id);
    }
}
