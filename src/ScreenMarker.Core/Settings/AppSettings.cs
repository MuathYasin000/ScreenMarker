using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.Hotkeys;
using ScreenMarker.Core.Tools;

namespace ScreenMarker.Core.Settings;

public sealed record AppSettings
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public AppearanceSettings Appearance { get; init; } = new();

    public DrawingSettings Drawing { get; init; } = new();

    public RenderingSettings Rendering { get; init; } = new();

    public HistorySettings History { get; init; } = new();

    public NotebookSettings Notebook { get; init; } = new();

    public BehaviorSettings Behavior { get; init; } = new();

    public Dictionary<string, HotkeyGesture> KeyboardShortcuts { get; init; } = CreateDefaultShortcuts();

    public static AppSettings CreateDefault()
    {
        return new AppSettings();
    }

    public static Dictionary<string, HotkeyGesture> CreateDefaultShortcuts()
    {
        return new Dictionary<string, HotkeyGesture>(StringComparer.OrdinalIgnoreCase)
        {
            [ToolIds.Freehand] = HotkeyGesture.Parse("Alt+D"),
            [ToolIds.Eraser] = HotkeyGesture.Parse("Alt+E"),
            [ToolIds.Line] = HotkeyGesture.Parse("Alt+S"),
            [ToolIds.Arrow] = HotkeyGesture.Parse("Alt+A"),
            [ToolIds.Rectangle] = HotkeyGesture.Parse("Alt+X"),
            [ToolIds.Notebook] = HotkeyGesture.Parse("Alt+V"),
            [ToolIds.Clear] = HotkeyGesture.Parse("Alt+C"),
            [ToolIds.Undo] = HotkeyGesture.Parse("Alt+F"),
            [ToolIds.Redo] = HotkeyGesture.Parse("Alt+Z"),
            [ToolIds.ExitDrawingMode] = HotkeyGesture.Parse("Escape"),
        };
    }
}
