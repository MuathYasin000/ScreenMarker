param(
    [string]$RepositoryRoot = (Split-Path -Parent $PSScriptRoot)
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$sourcePath = Join-Path $RepositoryRoot 'src\ScreenMarker.App\Assets\ScreenMarkerIconMaster.png'
$iconPath = Join-Path $RepositoryRoot 'src\ScreenMarker.App\Assets\ScreenMarker.ico'
$cursorDirectory = Join-Path $RepositoryRoot 'src\ScreenMarker.Rendering.Wpf\Assets'

if (-not (Test-Path -LiteralPath $sourcePath)) {
    throw "Icon master was not found: $sourcePath"
}

Add-Type -AssemblyName System.Drawing

$source = @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class ScreenMarkerVisualAssetGenerator
{
    private static readonly int[] IconSizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
    private static readonly int[] CursorSizes = { 32, 48, 64 };

    public static void Generate(string iconMasterPath, string iconPath, string cursorDirectory)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(iconPath));
        Directory.CreateDirectory(cursorDirectory);

        using (Image source = Image.FromFile(iconMasterPath))
        {
            List<byte[]> images = new List<byte[]>();
            foreach (int size in IconSizes)
            {
                images.Add(RenderIcon(source, size));
            }

            WriteIcon(iconPath, IconSizes, images);
        }

        WriteCursor(Path.Combine(cursorDirectory, "Pen.cur"), "Pen", 5, 27);
        WriteCursor(Path.Combine(cursorDirectory, "Eraser.cur"), "Eraser", 5, 25);
        WriteCursor(Path.Combine(cursorDirectory, "Line.cur"), "Line", 5, 26);
        WriteCursor(Path.Combine(cursorDirectory, "Arrow.cur"), "Arrow", 6, 25);
        WriteCursor(Path.Combine(cursorDirectory, "Rectangle.cur"), "Rectangle", 7, 24);
    }

    private static byte[] RenderIcon(Image source, int size)
    {
        using (Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            ConfigureGraphics(graphics);
            graphics.Clear(Color.Transparent);
            graphics.DrawImage(source, new Rectangle(0, 0, size, size));
            return EncodePng(bitmap);
        }
    }

    private static void WriteIcon(string path, int[] sizes, IList<byte[]> images)
    {
        using (FileStream stream = File.Create(path))
        using (BinaryWriter writer = new BinaryWriter(stream))
        {
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)sizes.Length);

            int offset = 6 + (16 * sizes.Length);
            for (int index = 0; index < sizes.Length; index++)
            {
                int size = sizes[index];
                writer.Write((byte)(size == 256 ? 0 : size));
                writer.Write((byte)(size == 256 ? 0 : size));
                writer.Write((byte)0);
                writer.Write((byte)0);
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write((uint)images[index].Length);
                writer.Write((uint)offset);
                offset += images[index].Length;
            }

            foreach (byte[] image in images)
            {
                writer.Write(image);
            }
        }
    }

    private static void WriteCursor(string path, string tool, int hotspotX, int hotspotY)
    {
        List<byte[]> images = new List<byte[]>();
        foreach (int size in CursorSizes)
        {
            images.Add(RenderCursor(tool, size));
        }

        using (FileStream stream = File.Create(path))
        using (BinaryWriter writer = new BinaryWriter(stream))
        {
            writer.Write((ushort)0);
            writer.Write((ushort)2);
            writer.Write((ushort)CursorSizes.Length);

            int offset = 6 + (16 * CursorSizes.Length);
            for (int index = 0; index < CursorSizes.Length; index++)
            {
                int size = CursorSizes[index];
                float scale = size / 32f;
                writer.Write((byte)size);
                writer.Write((byte)size);
                writer.Write((byte)0);
                writer.Write((byte)0);
                writer.Write((ushort)Math.Round(hotspotX * scale, MidpointRounding.AwayFromZero));
                writer.Write((ushort)Math.Round(hotspotY * scale, MidpointRounding.AwayFromZero));
                writer.Write((uint)images[index].Length);
                writer.Write((uint)offset);
                offset += images[index].Length;
            }

            foreach (byte[] image in images)
            {
                writer.Write(image);
            }
        }
    }

    private static byte[] RenderCursor(string tool, int size)
    {
        const int supersampling = 4;
        int renderSize = size * supersampling;

        using (Bitmap canvas = new Bitmap(renderSize, renderSize, PixelFormat.Format32bppArgb))
        using (Graphics graphics = Graphics.FromImage(canvas))
        {
            ConfigureGraphics(graphics);
            graphics.Clear(Color.Transparent);
            graphics.ScaleTransform(renderSize / 32f, renderSize / 32f);

            switch (tool)
            {
                case "Pen":
                    DrawPen(graphics);
                    break;
                case "Eraser":
                    DrawEraser(graphics);
                    break;
                case "Line":
                    DrawLine(graphics);
                    break;
                case "Arrow":
                    DrawArrow(graphics);
                    break;
                case "Rectangle":
                    DrawRectangle(graphics);
                    break;
                default:
                    throw new ArgumentOutOfRangeException("tool");
            }

            using (Bitmap result = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            using (Graphics output = Graphics.FromImage(result))
            {
                ConfigureGraphics(output);
                output.Clear(Color.Transparent);
                output.DrawImage(canvas, new Rectangle(0, 0, size, size));
                return EncodePng(result);
            }
        }
    }

    private static void DrawPen(Graphics graphics)
    {
        PointF[] shadow = Points(5.8f, 29f, 6.5f, 23.6f, 22.7f, 7.2f, 27.5f, 12f, 11.1f, 28.2f);
        FillPolygon(graphics, shadow, Color.FromArgb(90, 0, 0, 0));

        PointF[] body = Points(5f, 27.6f, 5.8f, 22.6f, 22f, 6.4f, 26.3f, 10.7f, 10.1f, 26.9f);
        FillAndOutlinePolygon(graphics, body, Color.FromArgb(255, 15, 23, 42), 1.35f);

        PointF[] barrel = Points(6.2f, 22.7f, 21.9f, 7f, 25.6f, 10.7f, 9.8f, 26.3f);
        using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(7, 7, 19, 19), Color.FromArgb(34, 211, 238), Color.FromArgb(59, 130, 246), 45f))
        {
            graphics.FillPolygon(brush, barrel);
        }
        OutlinePolygon(graphics, barrel, Color.FromArgb(255, 255, 255, 255), 0.75f);

        PointF[] cap = Points(21.8f, 7.1f, 24.2f, 4.7f, 28f, 8.5f, 25.5f, 10.8f);
        FillAndOutlinePolygon(graphics, cap, Color.FromArgb(251, 113, 133), 1.1f);

        PointF[] nib = Points(4.8f, 27.4f, 6.1f, 22.6f, 9.8f, 26.3f);
        FillAndOutlinePolygon(graphics, nib, Color.FromArgb(251, 191, 36), 0.9f);
        FillCircle(graphics, 5f, 27f, 1.1f, Color.FromArgb(255, 15, 23, 42));

        using (Pen highlight = NewPen(Color.FromArgb(220, 255, 255, 255), 0.9f))
        {
            graphics.DrawLine(highlight, 9.2f, 21.2f, 21.5f, 8.9f);
        }
    }

    private static void DrawEraser(Graphics graphics)
    {
        PointF[] shadow = Points(5.7f, 23.8f, 18.8f, 10.1f, 29.1f, 19.5f, 15.3f, 29.2f);
        FillPolygon(graphics, shadow, Color.FromArgb(90, 0, 0, 0));

        PointF[] body = Points(4.7f, 22.8f, 18.3f, 8.9f, 28.2f, 18.5f, 14.2f, 28.2f);
        FillAndOutlinePolygon(graphics, body, Color.FromArgb(255, 15, 23, 42), 1.5f);

        PointF[] eraser = Points(10.6f, 16.8f, 18.5f, 9.5f, 27.5f, 18.4f, 20.2f, 26.1f);
        using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(10, 9, 18, 18), Color.FromArgb(251, 113, 133), Color.FromArgb(244, 63, 94), 45f))
        {
            graphics.FillPolygon(brush, eraser);
        }

        PointF[] sleeve = Points(5.3f, 22.8f, 10.7f, 17.2f, 20f, 26.3f, 14.1f, 27.5f);
        using (LinearGradientBrush brush = new LinearGradientBrush(new RectangleF(5, 17, 15, 11), Color.FromArgb(34, 211, 238), Color.FromArgb(59, 130, 246), 20f))
        {
            graphics.FillPolygon(brush, sleeve);
        }

        using (Pen separator = NewPen(Color.White, 1.25f))
        {
            graphics.DrawLine(separator, 10.5f, 16.9f, 20.3f, 26.4f);
        }

        OutlinePolygon(graphics, body, Color.FromArgb(255, 255, 255, 255), 0.6f);
        FillCircle(graphics, 5f, 25f, 1.05f, Color.FromArgb(255, 15, 23, 42));
    }

    private static void DrawLine(Graphics graphics)
    {
        DrawToolLine(graphics, new PointF(5.7f, 27f), new PointF(26.7f, 6f), Color.FromArgb(85, 0, 0, 0), 5.5f);
        DrawToolLine(graphics, new PointF(5f, 26f), new PointF(26f, 5f), Color.FromArgb(255, 15, 23, 42), 5f);
        DrawToolLine(graphics, new PointF(5f, 26f), new PointF(26f, 5f), Color.White, 3f);
        DrawToolLine(graphics, new PointF(5f, 26f), new PointF(26f, 5f), Color.FromArgb(34, 211, 238), 1.7f);

        FillOutlinedCircle(graphics, 5f, 26f, 2.9f, Color.FromArgb(251, 191, 36));
        FillOutlinedCircle(graphics, 26f, 5f, 2.9f, Color.FromArgb(251, 113, 133));
        DrawCrosshair(graphics, 5f, 26f);
    }

    private static void DrawArrow(Graphics graphics)
    {
        DrawToolLine(graphics, new PointF(6.7f, 26f), new PointF(23.8f, 8.9f), Color.FromArgb(90, 0, 0, 0), 6f);
        DrawToolLine(graphics, new PointF(6f, 25f), new PointF(23.2f, 7.8f), Color.FromArgb(255, 15, 23, 42), 5.5f);
        DrawToolLine(graphics, new PointF(6f, 25f), new PointF(23.2f, 7.8f), Color.White, 3.5f);
        DrawToolLine(graphics, new PointF(6f, 25f), new PointF(23.2f, 7.8f), Color.FromArgb(34, 211, 238), 2f);

        PointF[] arrowhead = Points(27.5f, 4.5f, 25.3f, 14f, 21.9f, 10.4f, 17.8f, 11.2f, 21.1f, 7.8f, 17.4f, 4.7f);
        FillAndOutlinePolygon(graphics, arrowhead, Color.FromArgb(251, 113, 133), 1.35f);
        using (Pen highlight = NewPen(Color.FromArgb(235, 255, 255, 255), 0.8f))
        {
            graphics.DrawLine(highlight, 20f, 6.2f, 25.8f, 5.7f);
        }

        FillOutlinedCircle(graphics, 6f, 25f, 2.8f, Color.FromArgb(251, 191, 36));
        DrawCrosshair(graphics, 6f, 25f);
    }

    private static void DrawRectangle(Graphics graphics)
    {
        RectangleF shadow = new RectangleF(7.8f, 7.8f, 19f, 18f);
        using (Pen pen = NewPen(Color.FromArgb(90, 0, 0, 0), 5f))
        {
            graphics.DrawRectangle(pen, shadow.X, shadow.Y, shadow.Width, shadow.Height);
        }

        RectangleF bounds = new RectangleF(7f, 6f, 18f, 18f);
        using (Pen outline = NewPen(Color.FromArgb(255, 15, 23, 42), 5f))
        using (Pen white = NewPen(Color.White, 3f))
        using (Pen color = NewPen(Color.FromArgb(167, 139, 250), 1.7f))
        {
            graphics.DrawRectangle(outline, bounds.X, bounds.Y, bounds.Width, bounds.Height);
            graphics.DrawRectangle(white, bounds.X, bounds.Y, bounds.Width, bounds.Height);
            graphics.DrawRectangle(color, bounds.X, bounds.Y, bounds.Width, bounds.Height);
        }

        FillOutlinedSquare(graphics, 7f, 6f, 3.5f, Color.FromArgb(34, 211, 238));
        FillOutlinedSquare(graphics, 25f, 6f, 3.5f, Color.FromArgb(251, 191, 36));
        FillOutlinedSquare(graphics, 25f, 24f, 3.5f, Color.FromArgb(251, 113, 133));
        FillOutlinedSquare(graphics, 7f, 24f, 3.7f, Color.FromArgb(34, 211, 238));
        DrawCrosshair(graphics, 7f, 24f);
    }

    private static void ConfigureGraphics(Graphics graphics)
    {
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.CompositingQuality = CompositingQuality.HighQuality;
    }

    private static Pen NewPen(Color color, float width)
    {
        Pen pen = new Pen(color, width);
        pen.StartCap = LineCap.Round;
        pen.EndCap = LineCap.Round;
        pen.LineJoin = LineJoin.Round;
        return pen;
    }

    private static void DrawToolLine(Graphics graphics, PointF start, PointF end, Color color, float width)
    {
        using (Pen pen = NewPen(color, width))
        {
            graphics.DrawLine(pen, start, end);
        }
    }

    private static PointF[] Points(params float[] values)
    {
        PointF[] points = new PointF[values.Length / 2];
        for (int index = 0; index < points.Length; index++)
        {
            points[index] = new PointF(values[index * 2], values[(index * 2) + 1]);
        }

        return points;
    }

    private static void FillPolygon(Graphics graphics, PointF[] points, Color color)
    {
        using (SolidBrush brush = new SolidBrush(color))
        {
            graphics.FillPolygon(brush, points);
        }
    }

    private static void OutlinePolygon(Graphics graphics, PointF[] points, Color color, float width)
    {
        using (Pen pen = NewPen(color, width))
        {
            graphics.DrawPolygon(pen, points);
        }
    }

    private static void FillAndOutlinePolygon(Graphics graphics, PointF[] points, Color fill, float width)
    {
        FillPolygon(graphics, points, fill);
        OutlinePolygon(graphics, points, Color.FromArgb(255, 15, 23, 42), width);
    }

    private static void FillCircle(Graphics graphics, float centerX, float centerY, float radius, Color color)
    {
        using (SolidBrush brush = new SolidBrush(color))
        {
            graphics.FillEllipse(brush, centerX - radius, centerY - radius, radius * 2, radius * 2);
        }
    }

    private static void FillOutlinedCircle(Graphics graphics, float centerX, float centerY, float radius, Color fill)
    {
        FillCircle(graphics, centerX, centerY, radius, Color.FromArgb(255, 15, 23, 42));
        FillCircle(graphics, centerX, centerY, radius - 0.9f, Color.White);
        FillCircle(graphics, centerX, centerY, radius - 1.45f, fill);
    }

    private static void FillOutlinedSquare(Graphics graphics, float centerX, float centerY, float size, Color fill)
    {
        RectangleF outer = new RectangleF(centerX - (size / 2), centerY - (size / 2), size, size);
        RectangleF inner = RectangleF.Inflate(outer, -0.8f, -0.8f);
        using (SolidBrush outline = new SolidBrush(Color.FromArgb(255, 15, 23, 42)))
        using (SolidBrush color = new SolidBrush(fill))
        {
            graphics.FillRectangle(outline, outer);
            graphics.FillRectangle(color, inner);
        }
    }

    private static void DrawCrosshair(Graphics graphics, float centerX, float centerY)
    {
        using (Pen dark = NewPen(Color.FromArgb(255, 15, 23, 42), 0.9f))
        using (Pen light = NewPen(Color.White, 0.45f))
        {
            graphics.DrawLine(dark, centerX - 3.4f, centerY, centerX + 3.4f, centerY);
            graphics.DrawLine(dark, centerX, centerY - 3.4f, centerX, centerY + 3.4f);
            graphics.DrawLine(light, centerX - 3.1f, centerY, centerX + 3.1f, centerY);
            graphics.DrawLine(light, centerX, centerY - 3.1f, centerX, centerY + 3.1f);
        }
    }

    private static byte[] EncodePng(Bitmap bitmap)
    {
        using (MemoryStream stream = new MemoryStream())
        {
            bitmap.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }
    }
}
'@

Add-Type -TypeDefinition $source -ReferencedAssemblies System.Drawing
[ScreenMarkerVisualAssetGenerator]::Generate($sourcePath, $iconPath, $cursorDirectory)

Write-Host "Generated $iconPath"
Get-ChildItem -LiteralPath $cursorDirectory -Filter '*.cur' |
    Sort-Object Name |
    ForEach-Object { Write-Host "Generated $($_.FullName)" }
