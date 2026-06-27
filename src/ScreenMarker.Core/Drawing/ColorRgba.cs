using System.Globalization;

namespace ScreenMarker.Core.Drawing;

public readonly record struct ColorRgba(byte R, byte G, byte B, byte A)
{
    public static ColorRgba Red { get; } = new(220, 38, 38, 255);

    public static ColorRgba Blue { get; } = new(37, 99, 235, 255);

    public static ColorRgba Black { get; } = new(17, 24, 39, 255);

    public static ColorRgba White { get; } = new(255, 255, 255, 255);

    public string ToHex()
    {
        return $"#{A:X2}{R:X2}{G:X2}{B:X2}";
    }

    public static bool TryParseHex(string value, out ColorRgba color)
    {
        color = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();
        if (trimmed.StartsWith('#'))
        {
            trimmed = trimmed[1..];
        }

        if (trimmed.Length == 6)
        {
            trimmed = "FF" + trimmed;
        }

        if (trimmed.Length != 8 ||
            !uint.TryParse(trimmed, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var packed))
        {
            return false;
        }

        color = new ColorRgba(
            R: (byte)((packed >> 16) & 0xFF),
            G: (byte)((packed >> 8) & 0xFF),
            B: (byte)(packed & 0xFF),
            A: (byte)((packed >> 24) & 0xFF));
        return true;
    }
}
