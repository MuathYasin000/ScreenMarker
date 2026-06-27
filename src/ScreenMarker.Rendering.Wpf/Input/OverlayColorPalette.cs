using System.Windows.Input;
using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Rendering.Wpf.Input;

public sealed record OverlayColorPaletteItem(int ShortcutNumber, string Name, ColorRgba Color);

public static class OverlayColorPalette
{
    public static IReadOnlyList<OverlayColorPaletteItem> Items { get; } =
    [
        new(1, "Red", new ColorRgba(220, 38, 38, 255)),
        new(2, "Blue", new ColorRgba(37, 99, 235, 255)),
        new(3, "Black", new ColorRgba(17, 24, 39, 255)),
        new(4, "White", new ColorRgba(255, 255, 255, 255)),
        new(5, "Yellow", new ColorRgba(234, 179, 8, 255)),
        new(6, "Green", new ColorRgba(22, 163, 74, 255)),
        new(7, "Purple", new ColorRgba(147, 51, 234, 255)),
        new(8, "Orange", new ColorRgba(249, 115, 22, 255)),
        new(9, "Cyan", new ColorRgba(8, 145, 178, 255)),
    ];

    public static bool TryGetColor(int shortcutNumber, out ColorRgba color)
    {
        foreach (var item in Items)
        {
            if (item.ShortcutNumber == shortcutNumber)
            {
                color = item.Color;
                return true;
            }
        }

        color = default;
        return false;
    }

    public static bool TryGetShortcutNumber(Key key, out int shortcutNumber)
    {
        shortcutNumber = key switch
        {
            Key.D1 or Key.NumPad1 => 1,
            Key.D2 or Key.NumPad2 => 2,
            Key.D3 or Key.NumPad3 => 3,
            Key.D4 or Key.NumPad4 => 4,
            Key.D5 or Key.NumPad5 => 5,
            Key.D6 or Key.NumPad6 => 6,
            Key.D7 or Key.NumPad7 => 7,
            Key.D8 or Key.NumPad8 => 8,
            Key.D9 or Key.NumPad9 => 9,
            _ => 0,
        };

        return shortcutNumber != 0;
    }
}
