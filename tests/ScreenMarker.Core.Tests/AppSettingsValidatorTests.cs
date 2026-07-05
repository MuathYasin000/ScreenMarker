using ScreenMarker.Core.Settings;
using ScreenMarker.Core.Tools;

namespace ScreenMarker.Core.Tests;

public sealed class AppSettingsValidatorTests
{
    [Fact]
    public void CreateDefault_ProducesValidSettingsWithExpectedShortcuts()
    {
        var settings = AppSettings.CreateDefault();

        var validation = new AppSettingsValidator().Validate(settings);

        Assert.True(validation.IsValid, string.Join(Environment.NewLine, validation.Errors));
        Assert.Equal("Alt+D", settings.KeyboardShortcuts[ToolIds.Freehand].ToString());
        Assert.Equal("Alt+E", settings.KeyboardShortcuts[ToolIds.Eraser].ToString());
        Assert.Equal("Escape", settings.KeyboardShortcuts[ToolIds.ExitDrawingMode].ToString());
        Assert.Equal(144, settings.Rendering.ActiveFrameRateLimit);
    }

    [Fact]
    public void Validate_RejectsUnknownShortcutAction()
    {
        var settings = AppSettings.CreateDefault() with
        {
            KeyboardShortcuts = new Dictionary<string, Core.Hotkeys.HotkeyGesture>(AppSettings.CreateDefaultShortcuts())
            {
                ["future-action"] = Core.Hotkeys.HotkeyGesture.Parse("Alt+Q"),
            },
        };

        var validation = new AppSettingsValidator().Validate(settings);

        Assert.False(validation.IsValid);
        Assert.Contains(validation.Errors, error => error.Contains("future-action", StringComparison.Ordinal));
    }
}
