using ScreenMarker.Core.Hotkeys;

namespace ScreenMarker.Core.Tests;

public sealed class HotkeyGestureTests
{
    [Fact]
    public void Parse_RoundTripsHumanReadableGesture()
    {
        var gesture = HotkeyGesture.Parse("Ctrl+Alt+D");

        Assert.Equal(HotkeyKey.D, gesture.Key);
        Assert.Equal(HotkeyModifiers.Control | HotkeyModifiers.Alt, gesture.Modifiers);
        Assert.Equal("Ctrl+Alt+D", gesture.ToString());
    }

    [Fact]
    public void DetectInternalConflicts_ReportsDuplicateGesture()
    {
        var shortcuts = new Dictionary<string, HotkeyGesture>
        {
            ["one"] = HotkeyGesture.Parse("Alt+D"),
            ["two"] = HotkeyGesture.Parse("Alt+D"),
        };

        var conflicts = ShortcutConflictDetector.DetectInternalConflicts(shortcuts);

        var conflict = Assert.Single(conflicts);
        Assert.Equal("one", conflict.FirstActionId);
        Assert.Equal("two", conflict.SecondActionId);
    }
}
