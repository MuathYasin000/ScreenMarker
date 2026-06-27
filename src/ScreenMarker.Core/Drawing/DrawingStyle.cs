namespace ScreenMarker.Core.Drawing;

public sealed record DrawingStyle(ColorRgba Color, double Thickness, double Opacity)
{
    public static DrawingStyle Default { get; } = new(ColorRgba.Red, 4, 1);

    public void Validate()
    {
        if (Thickness <= 0 || double.IsNaN(Thickness) || double.IsInfinity(Thickness))
        {
            throw new InvalidOperationException("Drawing thickness must be a finite positive value.");
        }

        if (Opacity is < 0 or > 1 || double.IsNaN(Opacity))
        {
            throw new InvalidOperationException("Drawing opacity must be between 0 and 1.");
        }
    }
}
