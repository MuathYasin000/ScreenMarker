using ScreenMarker.Core.Hotkeys;
using ScreenMarker.Core.Tools;
using ScreenMarker.Infrastructure.Profiles;

namespace ScreenMarker.Infrastructure.Tests;

public sealed class ShortcutProfileServiceTests
{
    [Fact]
    public void ExportAndImport_RoundTripsKnownShortcuts()
    {
        var service = new ShortcutProfileService();
        var shortcuts = new Dictionary<string, HotkeyGesture>
        {
            [ToolIds.Freehand] = HotkeyGesture.Parse("Ctrl+Alt+D"),
        };

        var json = service.Export("Testing", shortcuts);
        var result = service.Import(json);

        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Errors));
        Assert.Equal(HotkeyGesture.Parse("Ctrl+Alt+D"), result.Shortcuts[ToolIds.Freehand]);
    }

    [Fact]
    public void Import_IgnoresUnknownFutureActions()
    {
        var service = new ShortcutProfileService();
        var json = """
            {
              "schemaVersion": 1,
              "profileName": "Future",
              "createdAt": "2026-06-27T00:00:00Z",
              "shortcuts": {
                "freehand": { "key": "d", "modifiers": "control" },
                "futureTool": { "key": "q", "modifiers": "alt" }
              }
            }
            """;

        var result = service.Import(json);

        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Errors));
        Assert.Contains("futureTool", result.IgnoredActionIds);
        Assert.False(result.Shortcuts.ContainsKey("futureTool"));
    }

    [Fact]
    public void Import_ClearsRetiredAltGAndPreservesOtherBindings()
    {
        var service = new ShortcutProfileService();
        var shortcuts = new Dictionary<string, HotkeyGesture>
        {
            [ToolIds.Redo] = HotkeyGesture.Parse("Alt+G"),
            [ToolIds.Line] = HotkeyGesture.Parse("Ctrl+Alt+G"),
        };

        var result = service.Import(service.Export("Legacy", shortcuts));

        Assert.True(result.IsValid);
        Assert.Equal(HotkeyGesture.None, result.Shortcuts[ToolIds.Redo]);
        Assert.Equal(shortcuts[ToolIds.Line], result.Shortcuts[ToolIds.Line]);
    }

    [Fact]
    public void Import_RejectsDuplicateShortcuts()
    {
        var service = new ShortcutProfileService();
        var shortcuts = new Dictionary<string, HotkeyGesture>
        {
            [ToolIds.Freehand] = HotkeyGesture.Parse("Alt+D"),
            [ToolIds.Line] = HotkeyGesture.Parse("Alt+D"),
        };

        var result = service.Import(service.Export("Duplicate", shortcuts));

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }
}
