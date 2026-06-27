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

        if (Elements.Any(existing => existing.Id == element.Id))
        {
            throw new InvalidOperationException($"A drawing element with id '{element.Id}' already exists.");
        }

        return new DrawingCanvasState(Elements.Concat([element]));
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

        var result = Elements.ToList();
        foreach (var element in elements)
        {
            if (result.Any(existing => existing.Id == element.Id))
            {
                continue;
            }

            result.Add(element);
        }

        return new DrawingCanvasState(result);
    }
}
