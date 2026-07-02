using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.History;

public sealed class RemoveDrawingElementsCommand : IDrawingCommand
{
    private readonly IReadOnlyList<RemovedElement> _removedElements;

    public RemoveDrawingElementsCommand(IEnumerable<IDrawingElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        _removedElements = elements.Select((element, index) => new RemovedElement(index, element)).ToArray();
        if (_removedElements.Count == 0)
        {
            throw new ArgumentException("At least one drawing element is required.", nameof(elements));
        }
    }

    private RemoveDrawingElementsCommand(IEnumerable<RemovedElement> removedElements)
    {
        _removedElements = removedElements.ToArray();
        if (_removedElements.Count == 0)
        {
            throw new ArgumentException("At least one drawing element is required.", nameof(removedElements));
        }
    }

    public IReadOnlyList<IDrawingElement> Elements => _removedElements.Select(removed => removed.Element).ToArray();

    public string Description => _removedElements.Count == 1 ? $"Erase {_removedElements[0].Element.Kind}" : $"Erase {_removedElements.Count} elements";

    public static RemoveDrawingElementsCommand FromElementIds(DrawingCanvasState state, IEnumerable<Guid> elementIds)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(elementIds);

        var ids = elementIds.ToHashSet();
        var removedElements = state.Elements
            .Select((element, index) => new RemovedElement(index, element))
            .Where(removed => ids.Contains(removed.Element.Id))
            .ToArray();

        return new RemoveDrawingElementsCommand(removedElements);
    }

    public DrawingCanvasState Execute(DrawingCanvasState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        return state.RemoveRange(_removedElements.Select(removed => removed.Element.Id));
    }

    public DrawingCanvasState Undo(DrawingCanvasState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var elements = state.Elements.ToList();
        var existingIds = new HashSet<Guid>(elements.Select(element => element.Id));
        foreach (var removed in _removedElements.OrderBy(removed => removed.Index))
        {
            if (!existingIds.Add(removed.Element.Id))
            {
                continue;
            }

            elements.Insert(Math.Clamp(removed.Index, 0, elements.Count), removed.Element);
        }

        return new DrawingCanvasState(elements);
    }

    private sealed record RemovedElement(int Index, IDrawingElement Element);
}
