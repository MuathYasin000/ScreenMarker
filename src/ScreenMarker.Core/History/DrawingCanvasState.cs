using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.History;

public sealed record DrawingCanvasState
{
    public DrawingCanvasState()
        : this(Array.Empty<IDrawingElement>())
    {
    }

    public DrawingCanvasState(IEnumerable<IDrawingElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        Elements = elements.ToArray();
    }

    public IReadOnlyList<IDrawingElement> Elements { get; }

    public DrawingCanvasState Add(IDrawingElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        var result = new IDrawingElement[Elements.Count + 1];
        for (var i = 0; i < Elements.Count; i++)
        {
            var existing = Elements[i];
            if (existing.Id == element.Id)
            {
                throw new InvalidOperationException($"A drawing element with id '{element.Id}' already exists.");
            }

            result[i] = existing;
        }

        result[^1] = element;
        return new DrawingCanvasState(result);
    }

    public DrawingCanvasState Remove(Guid elementId)
    {
        return new DrawingCanvasState(Elements.Where(element => element.Id != elementId));
    }

    public DrawingCanvasState Clear()
    {
        return new DrawingCanvasState();
    }

    public DrawingCanvasState AddRange(IEnumerable<IDrawingElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);

        var result = new List<IDrawingElement>(Elements);
        var ids = new HashSet<Guid>(Elements.Select(element => element.Id));
        foreach (var element in elements)
        {
            if (!ids.Add(element.Id))
            {
                continue;
            }

            result.Add(element);
        }

        return new DrawingCanvasState(result);
    }
}
