using System.Windows.Input;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Rendering.Wpf.Input;

namespace ScreenMarker.Rendering.Tests;

public sealed class OverlayColorPaletteTests
{
    [Theory]
    [InlineData(Key.D1, 1)]
    [InlineData(Key.NumPad5, 5)]
    [InlineData(Key.D9, 9)]
    public void TryGetShortcutNumber_MapsTopRowAndNumpadKeys(Key key, int expected)
    {
        var mapped = OverlayColorPalette.TryGetShortcutNumber(key, out var shortcutNumber);

        Assert.True(mapped);
        Assert.Equal(expected, shortcutNumber);
    }

    [Fact]
    public void TryGetColor_ReturnsPaletteColor()
    {
        var found = OverlayColorPalette.TryGetColor(1, out var color);

        Assert.True(found);
        Assert.Equal(new ColorRgba(220, 38, 38, 255), color);
    }
}
