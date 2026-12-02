using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using GdiPixelFormat = System.Drawing.Imaging.PixelFormat;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace ScreenMarker.App.Navigation;

internal readonly record struct NavigationPlacement(Drawing.Rectangle Bounds, double Width, double Height)
{
    public static NavigationPlacement CenteredAt(Drawing.Point anchor, double width, double height, double verticalAnchor)
    {
        return Fit(anchor, Forms.Screen.FromPoint(anchor).WorkingArea, width, height, verticalAnchor, MonitorScale(anchor));
    }

    public static NavigationPlacement BesidePointer(Drawing.Point pointer, double width, double height)
    {
        var workArea = Forms.Screen.FromPoint(pointer).WorkingArea;
        var scale = MonitorScale(pointer);
        var widthInPixels = (int)Math.Round(width * scale);
        var offset = (int)Math.Round(24 * scale);
        var x = pointer.X + offset + widthInPixels + offset < workArea.Right
            ? pointer.X + offset + widthInPixels / 2
            : pointer.X - offset - widthInPixels / 2;
        return Fit(new Drawing.Point(x, pointer.Y + offset / 2), workArea, width, height, 0.5, scale);
    }

    private static double MonitorScale(Drawing.Point point)
    {
        var monitor = MonitorFromPoint(point, 2);
        return GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0 && dpi > 0 ? dpi / 96.0 : 1;
    }

    internal static NavigationPlacement Fit(Drawing.Point anchor, Drawing.Rectangle workArea,
        double width, double height, double verticalAnchor, double scale)
    {
        var margin = (int)Math.Round(8 * scale);
        workArea.Inflate(-margin, -margin);

        var widthInPixels = Math.Min(workArea.Width, (int)Math.Round(width * scale));
        var heightInPixels = Math.Min(workArea.Height, (int)Math.Round(height * scale));
        var x = Math.Clamp(anchor.X - widthInPixels / 2, workArea.Left, workArea.Right - widthInPixels);
        var y = Math.Clamp(anchor.Y - (int)Math.Round(heightInPixels * verticalAnchor), workArea.Top, workArea.Bottom - heightInPixels);
        return new NavigationPlacement(new Drawing.Rectangle(x, y, widthInPixels, heightInPixels),
            widthInPixels / scale, heightInPixels / scale);
    }

    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(Drawing.Point point, uint flags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(nint monitor, int dpiType, out uint dpiX, out uint dpiY);
}

internal static class DesktopGlass
{
    private const int SampleSize = 42;
    private const int Halftone = 4;
    private const uint SourceCopy = 0x00CC0020;

    public static BitmapSource? Capture(Drawing.Rectangle region)
    {
        using var reduced = Sample(region);
        if (reduced is null)
        {
            return null;
        }

        var bits = reduced.LockBits(new Drawing.Rectangle(0, 0, reduced.Width, reduced.Height),
            ImageLockMode.ReadOnly, GdiPixelFormat.Format24bppRgb);
        try
        {
            var image = BitmapSource.Create(reduced.Width, reduced.Height, 96, 96,
                PixelFormats.Bgr24, null, bits.Scan0, bits.Stride * reduced.Height, bits.Stride);
            image.Freeze();
            return image;
        }
        finally
        {
            reduced.UnlockBits(bits);
        }
    }

    public static Drawing.Bitmap? Sample(Drawing.Rectangle region)
    {
        if (region.Width <= 0 || region.Height <= 0)
        {
            return null;
        }

        var reduced = new Drawing.Bitmap(SampleSize, SampleSize, GdiPixelFormat.Format24bppRgb);
        try
        {
            if (TrySample(region, reduced))
            {
                return reduced;
            }

            using var original = new Drawing.Bitmap(region.Width, region.Height, GdiPixelFormat.Format24bppRgb);
            using (var grab = Drawing.Graphics.FromImage(original))
            {
                grab.CopyFromScreen(region.Location, Drawing.Point.Empty, region.Size);
            }

            using var graphics = Drawing.Graphics.FromImage(reduced);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.DrawImage(original, 0, 0, SampleSize, SampleSize);
            return reduced;
        }
        catch (ExternalException)
        {
            // An unavailable desktop composition surface uses the normal tint.
        }

        reduced.Dispose();
        return null;
    }

    private static bool TrySample(Drawing.Rectangle region, Drawing.Bitmap reduced)
    {
        var desktop = GetDC(0);
        if (desktop == 0)
        {
            return false;
        }

        try
        {
            using var graphics = Drawing.Graphics.FromImage(reduced);
            var destination = graphics.GetHdc();
            try
            {
                return SetStretchBltMode(destination, Halftone) != 0
                    && SetBrushOrgEx(destination, 0, 0, 0)
                    && StretchBlt(destination, 0, 0, SampleSize, SampleSize,
                        desktop, region.X, region.Y, region.Width, region.Height, SourceCopy);
            }
            finally
            {
                graphics.ReleaseHdc(destination);
            }
        }
        finally
        {
            _ = ReleaseDC(0, desktop);
        }
    }

    [DllImport("user32.dll")]
    private static extern nint GetDC(nint window);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint window, nint dc);

    [DllImport("gdi32.dll")]
    private static extern int SetStretchBltMode(nint dc, int mode);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetBrushOrgEx(nint dc, int x, int y, nint previous);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool StretchBlt(nint target, int targetX, int targetY, int targetWidth, int targetHeight,
        nint source, int sourceX, int sourceY, int sourceWidth, int sourceHeight, uint operation);
}
