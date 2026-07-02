namespace ScreenMarker.Core.Tools;

public sealed class ToolRegistry
{
    private readonly IReadOnlyDictionary<string, ToolDefinition> _toolsById;

    public ToolRegistry(IEnumerable<ToolDefinition> tools)
    {
        ArgumentNullException.ThrowIfNull(tools);

        _toolsById = tools.ToDictionary(tool => tool.Id, StringComparer.OrdinalIgnoreCase);
    }

    public static ToolRegistry CreateDefault()
    {
        return new ToolRegistry(
        [
            new ToolDefinition(ToolIds.Freehand, "Freehand Draw", CreatesDrawingElement: true),
            new ToolDefinition(ToolIds.Eraser, "Eraser", CreatesDrawingElement: false),
            new ToolDefinition(ToolIds.Line, "Straight Line", CreatesDrawingElement: true),
            new ToolDefinition(ToolIds.Arrow, "Arrow", CreatesDrawingElement: true),
            new ToolDefinition(ToolIds.Rectangle, "Rectangle", CreatesDrawingElement: true),
            new ToolDefinition(ToolIds.Notebook, "Notebook Mode", CreatesDrawingElement: false),
            new ToolDefinition(ToolIds.Clear, "Clear Canvas", CreatesDrawingElement: false),
            new ToolDefinition(ToolIds.Undo, "Undo", CreatesDrawingElement: false),
            new ToolDefinition(ToolIds.Redo, "Redo", CreatesDrawingElement: false),
            new ToolDefinition(ToolIds.ExitDrawingMode, "Exit Drawing Mode", CreatesDrawingElement: false),
        ]);
    }

    public IReadOnlyCollection<ToolDefinition> Tools => _toolsById.Values.ToArray();

    public bool Contains(string id)
    {
        return _toolsById.ContainsKey(id);
    }

    public ToolDefinition GetRequired(string id)
    {
        if (_toolsById.TryGetValue(id, out var tool))
        {
            return tool;
        }

        throw new KeyNotFoundException($"Unknown tool id '{id}'.");
    }
}
