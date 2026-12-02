using ScreenMarker.Core.Tools;

namespace ScreenMarker.App.Navigation;

internal sealed record NavigationGlyph(string Label, string Path)
{
    public static NavigationGlyph? ForAction(string actionId) => actionId switch
    {
        ToolIds.Freehand => new("Pen", "M4 19 L5 14 L16 3 L21 8 L10 19 Z M13 6 L18 11"),
        ToolIds.Eraser => new("Eraser", "M3 15 L14 4 Q15 3 16 4 L21 9 Q22 10 21 11 L13 19 H7 Z M8 10 L16 18 M13 19 H21"),
        ToolIds.Line => new("Line", "M5 19 L19 5"),
        ToolIds.Arrow => new("Arrow", "M5 19 L19 5 M11 5 H19 V13"),
        ToolIds.Rectangle => new("Rectangle", "M5 5 H19 Q20 5 20 6 V18 Q20 19 19 19 H5 Q4 19 4 18 V6 Q4 5 5 5 Z"),
        ToolIds.Notebook => new("Notebook", "M7 4 H18 Q20 4 20 6 V18 Q20 20 18 20 H7 Q5 20 5 18 V6 Q5 4 7 4 Z M9 4 V20 M12 9 H17 M12 13 H17"),
        ToolIds.Undo => new("Undo", "M10 6 L5 11 L10 16 M5 11 H15 Q21 11 21 17"),
        ToolIds.Redo => new("Redo", "M14 6 L19 11 L14 16 M19 11 H9 Q3 11 3 17"),
        ToolIds.Clear => new("Clear drawings", "M5 6 H19 M9 6 V4 H15 V6 M7 6 L8 20 H16 L17 6 M10 10 V16 M14 10 V16"),
        ToolIds.ExitDrawingMode => new("Drawing off", "M6 6 L18 18 M18 6 L6 18"),
        _ => null,
    };
}