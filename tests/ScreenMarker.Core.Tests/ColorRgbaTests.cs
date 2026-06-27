using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Core.Tests;

public sealed class ColorRgbaTests
{
    [Theory]
    [InlineData("#DC2626", 220, 38, 38, 255)]
    [InlineData("#80DC2626", 220, 38, 38, 128)]
    public void TryParseHex_ParsesRgbAndArgbValues(string value, byte red, byte green, byte blue, byte alpha)
    {
        var parsed = ColorRgba.TryParseHex(value, out var color);

        Assert.True(parsed);
        Assert.Equal(new ColorRgba(red, green, blue, alpha), color);
    }

    [Theory]
    [InlineData("")]
    [InlineData("#12345")]
    [InlineData("#GG2626")]
    public void TryParseHex_RejectsInvalidValues(string value)
    {
        Assert.False(ColorRgba.TryParseHex(value, out _));
    }
}
