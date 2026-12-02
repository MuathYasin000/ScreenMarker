param(
    [string]$RepositoryRoot = (Split-Path -Parent $PSScriptRoot),
    [switch]$CursorsOnly
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$sourcePath = Join-Path $RepositoryRoot 'src\ScreenMarker.App\Assets\ScreenMarkerIconMaster.png'
$iconPath = Join-Path $RepositoryRoot 'src\ScreenMarker.App\Assets\ScreenMarker.ico'
$cursorDirectory = Join-Path $RepositoryRoot 'src\ScreenMarker.Rendering.Wpf\Assets'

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

    public static void Generate(string iconMasterPath, string iconPath, string cursorDirectory, bool cursorsOnly)
    {
        Directory.CreateDirectory(cursorDirectory);

        if (!cursorsOnly)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(iconPath));
            using (Bitmap master = RenderMark(512))
            {
                master.Save(iconMasterPath, ImageFormat.Png);
                List<byte[]> images = new List<byte[]>();
                foreach (int size in IconSizes)
                {
                    using (Bitmap icon = RenderMark(size))
                    {
                        images.Add(EncodePng(icon));
                    }
                }

                WriteIcon(iconPath, IconSizes, images);
            }
        }

        WriteCursor(Path.Combine(cursorDirectory, "Pen.cur"), "Pen", 5, 27);
        WriteCursor(Path.Combine(cursorDirectory, "Eraser.cur"), "Eraser", 5, 25);
        WriteCursor(Path.Combine(cursorDirectory, "Line.cur"), "Line", 5, 26);
        WriteCursor(Path.Combine(cursorDirectory, "Arrow.cur"), "Arrow", 24, 7);
        WriteCursor(Path.Combine(cursorDirectory, "Rectangle.cur"), "Rectangle", 7, 24);
    }

    private static Bitmap RenderMark(int size)
    {
        Bitmap bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            ConfigureGraphics(graphics);
            graphics.Clear(Color.Transparent);
            graphics.ScaleTransform(size / 256f, size / 256f);
            RectangleF bounds = new RectangleF(8, 8, 240, 240);
            using (GraphicsPath tile = RoundedSquare(bounds, 58))
            using (LinearGradientBrush surface = new LinearGradientBrush(bounds,
                Color.FromArgb(77, 49, 146), Color.FromArgb(23, 16, 58), 70))
            using (Pen edge = new Pen(Color.FromArgb(106, 198, 168, 255), 2))
            {
                graphics.FillPath(surface, tile);
                graphics.DrawPath(edge, tile);
            }

            if (size >= 32)
            {
                using (GraphicsPath display = RoundedSquare(new RectangleF(46, 48, 164, 160), 29))
                using (Pen frame = new Pen(Color.FromArgb(100, 185, 173, 248), 4))
                {
                    graphics.DrawPath(frame, display);
                }
            }

            using (GraphicsPath ink = new GraphicsPath())
            using (LinearGradientBrush color = new LinearGradientBrush(new Rectangle(45, 60, 164, 134),
                Color.FromArgb(255, 106, 107), Color.FromArgb(255, 216, 134), -34))
            using (Pen under = new Pen(Color.FromArgb(100, 18, 9, 39), 30))
            using (Pen stroke = new Pen(color, size <= 20 ? 28 : 24))
            {
                ink.AddBezier(56, 169, 83, 169, 87, 106, 110, 111);
                ink.AddBezier(110, 111, 125, 114, 126, 151, 141, 145);
                ink.AddBezier(141, 145, 160, 138, 171, 108, 197, 77);
                under.StartCap = under.EndCap = stroke.StartCap = stroke.EndCap = LineCap.Round;
                under.LineJoin = stroke.LineJoin = LineJoin.Round;
                graphics.DrawPath(under, ink);
                graphics.DrawPath(stroke, ink);
            }

            using (SolidBrush nib = new SolidBrush(Color.FromArgb(255, 247, 223)))
            {
                float dot = size <= 20 ? 18 : 12;
                graphics.FillEllipse(nib, 197 - dot / 2, 77 - dot / 2, dot, dot);
            }
        }

        return bitmap;
    }

    private static GraphicsPath RoundedSquare(RectangleF bounds, float radius)
    {
        float diameter = radius * 2;
        GraphicsPath path = new GraphicsPath();
        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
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

    private static readonly Color CursorInk = Color.FromArgb(26, 23, 22);
    private static readonly Color CursorLight = Color.FromArgb(255, 249, 239);
    private static readonly Color CursorAccent = Color.FromArgb(244, 151, 81);

    private static void DrawPen(Graphics graphics)
    {
        using (GraphicsPath pen = new GraphicsPath())
        {
            pen.AddPolygon(Points(5, 27, 7, 20, 20, 7, 24, 11, 11, 24));
            pen.StartFigure();
            pen.AddLine(17, 10, 21, 14);
            DrawCursorMark(graphics, pen);
        }

        DrawHotspot(graphics, 5, 27);
    }

    private static void DrawEraser(Graphics graphics)
    {
        using (GraphicsPath eraser = new GraphicsPath())
        {
            eraser.AddPolygon(Points(8, 24, 6, 20, 17, 9, 24, 16, 16, 24));
            eraser.StartFigure();
            eraser.AddLine(11, 15, 18, 22);
            DrawCursorMark(graphics, eraser);
        }

        DrawHotspot(graphics, 5, 25);
    }

    private static void DrawLine(Graphics graphics)
    {
        using (GraphicsPath line = new GraphicsPath())
        {
            line.AddLine(5, 26, 24, 7);
            line.StartFigure();
            line.AddEllipse(22, 5, 4, 4);
            DrawCursorMark(graphics, line);
        }

        DrawHotspot(graphics, 5, 26);
    }

    private static void DrawArrow(Graphics graphics)
    {
        using (GraphicsPath arrow = new GraphicsPath())
        {
            arrow.AddLine(6, 25, 24, 7);
            arrow.StartFigure();
            arrow.AddLines(Points(16, 7, 24, 7, 24, 15));
            DrawCursorMark(graphics, arrow);
        }

        DrawHotspot(graphics, 24, 7);
    }

    private static void DrawRectangle(Graphics graphics)
    {
        using (GraphicsPath rectangle = new GraphicsPath())
        {
            rectangle.AddRectangle(new RectangleF(7, 8, 17, 16));
            DrawCursorMark(graphics, rectangle);
        }

        DrawHotspot(graphics, 7, 24);
    }

    private static void DrawCursorMark(Graphics graphics, GraphicsPath mark)
    {
        using (Pen outline = NewPen(CursorInk, 4))
        using (Pen face = NewPen(CursorLight, 1.65f))
        {
            graphics.DrawPath(outline, mark);
            graphics.DrawPath(face, mark);
        }
    }

    private static void DrawHotspot(Graphics graphics, float x, float y)
    {
        using (SolidBrush outline = new SolidBrush(CursorInk))
        using (SolidBrush face = new SolidBrush(CursorAccent))
        {
            graphics.FillEllipse(outline, x - 2.6f, y - 2.6f, 5.2f, 5.2f);
            graphics.FillEllipse(face, x - 1.35f, y - 1.35f, 2.7f, 2.7f);
        }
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

    private static PointF[] Points(params float[] values)
    {
        PointF[] points = new PointF[values.Length / 2];
        for (int index = 0; index < points.Length; index++)
        {
            points[index] = new PointF(values[index * 2], values[(index * 2) + 1]);
        }

        return points;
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
[ScreenMarkerVisualAssetGenerator]::Generate($sourcePath, $iconPath, $cursorDirectory, $CursorsOnly.IsPresent)

if (-not $CursorsOnly) { Write-Host "Generated $iconPath" }
Get-ChildItem -LiteralPath $cursorDirectory -Filter '*.cur' |
    Sort-Object Name |
    ForEach-Object { Write-Host "Generated $($_.FullName)" }
