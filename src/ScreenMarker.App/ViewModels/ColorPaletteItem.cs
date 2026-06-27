using System.Windows.Media;
using ScreenMarker.Core.Drawing;
using WpfBrush = System.Windows.Media.Brush;
using WpfColor = System.Windows.Media.Color;
using WpfSolidColorBrush = System.Windows.Media.SolidColorBrush;

namespace ScreenMarker.App.ViewModels;

public sealed class ColorPaletteItem
{
    public ColorPaletteItem(int shortcutNumber, string name, ColorRgba color)
    {
        ShortcutNumber = shortcutNumber;
        Name = name;
        Color = color;
        Hex = color.ToHex();

        var brush = new WpfSolidColorBrush(WpfColor.FromArgb(color.A, color.R, color.G, color.B));
        brush.Freeze();
        Brush = brush;
    }

    public int ShortcutNumber { get; }

    public string Name { get; }

    public ColorRgba Color { get; }

    public string Hex { get; }

    public WpfBrush Brush { get; }

    public string ToolTip => $"{ShortcutNumber} - {Name}";
}
