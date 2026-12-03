using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Windows;
using ScreenMarker.App.Native;
using ScreenMarker.App.Navigation;
using ScreenMarker.App.Themes;
using ScreenMarker.Core.Application;
using ScreenMarker.Core.Settings;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;
using WpfApplication = System.Windows.Application;
using WpfBrush = System.Windows.Media.SolidColorBrush;

namespace ScreenMarker.App.Tray;

internal sealed class GlassTrayMenu : Forms.ContextMenuStrip
{
    private readonly Func<AppearanceMode> _mode;
    private readonly MenuRenderer _glassRenderer;
    private readonly Drawing.Font _menuFont = new("Segoe UI Variable Text", 9.5f);
    private readonly Drawing.Font _glyphFont = new("Segoe Fluent Icons", 10f);

    public GlassTrayMenu(Func<AppearanceMode> mode)
    {
        _mode = mode;
        _glassRenderer = new MenuRenderer(_glyphFont);
        AccessibleName = ScreenMarkerIdentity.DisplayName;
        ShowImageMargin = false;
        ShowCheckMargin = false;
        Font = _menuFont;
        Padding = new Forms.Padding(7);
        MinimumSize = new Drawing.Size(178, 0);
        Renderer = _glassRenderer;
    }

    protected override void OnOpening(CancelEventArgs e)
    {
        base.OnOpening(e);
        if (e.Cancel || WpfApplication.Current.MainWindow is not Window owner)
        {
            return;
        }

        var transparent = NavigationAppearance.Apply(_mode(), ThemePreferenceStore.ReadUseWindowsAccent());
        var highContrast = SystemParameters.HighContrast;
        var panel = Resolve(owner, "GlassPanelBrush", Drawing.SystemColors.Menu);
        _glassRenderer.Background = highContrast ? Drawing.SystemColors.Menu : panel;
        _glassRenderer.Foreground = highContrast ? Drawing.SystemColors.MenuText
            : Resolve(owner, "GlassTextBrush", Drawing.SystemColors.MenuText);
        _glassRenderer.Highlight = highContrast ? Drawing.SystemColors.MenuHighlight
            : Resolve(owner, "GlassSelectedBrush", Drawing.SystemColors.MenuHighlight);
        _glassRenderer.Edge = highContrast ? Drawing.SystemColors.MenuText
            : Resolve(owner, "GlassButtonEdgeBrush", Drawing.SystemColors.ControlDark);
        _glassRenderer.Muted = highContrast ? Drawing.SystemColors.MenuText
            : Resolve(owner, "GlassMutedTextBrush", Drawing.SystemColors.MenuText);
        _glassRenderer.SelectedForeground = highContrast ? Drawing.SystemColors.HighlightText
            : Resolve(owner, "GlassSelectedTextBrush", Drawing.SystemColors.MenuText);
        _glassRenderer.HighContrast = highContrast;

        var dark = panel.GetBrightness() < 0.5;
        NativeAppearance.ApplyFrame(Handle, dark, popup: true);
        _glassRenderer.ClearSnapshot();
        if (transparent)
        {
            var cursor = Forms.Cursor.Position;
            var workingArea = Forms.Screen.FromPoint(cursor).WorkingArea;
            var size = GetPreferredSize(Drawing.Size.Empty);
            var x = Math.Clamp(cursor.X, workingArea.Left, Math.Max(workingArea.Left, workingArea.Right - size.Width));
            var y = Math.Clamp(cursor.Y, workingArea.Top, Math.Max(workingArea.Top, workingArea.Bottom - size.Height));
            _glassRenderer.Snapshot = DesktopGlass.Sample(new Drawing.Rectangle(x, y, size.Width, size.Height));
        }
    }

    protected override void OnClosed(Forms.ToolStripDropDownClosedEventArgs e)
    {
        _glassRenderer.ClearSnapshot();
        base.OnClosed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _glassRenderer.ClearSnapshot();
        }

        base.Dispose(disposing);
        if (disposing)
        {
            _menuFont.Dispose();
            _glyphFont.Dispose();
        }
    }

    private static Drawing.Color Resolve(Window window, string key, Drawing.Color fallback) =>
        window.TryFindResource(key) is WpfBrush brush ? Drawing.Color.FromArgb(brush.Color.R, brush.Color.G, brush.Color.B) : fallback;

    private sealed class MenuRenderer(Drawing.Font glyphFont) : Forms.ToolStripRenderer
    {
        public Drawing.Color Background { get; set; }
        public Drawing.Color Foreground { get; set; }
        public Drawing.Color Highlight { get; set; }
        public Drawing.Color Edge { get; set; }
        public Drawing.Color Muted { get; set; }
        public Drawing.Color SelectedForeground { get; set; }
        public bool HighContrast { get; set; }
        public Drawing.Bitmap? Snapshot { get; set; }

        public void ClearSnapshot()
        {
            Snapshot?.Dispose();
            Snapshot = null;
        }

        protected override void OnRenderToolStripBackground(Forms.ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(Background);
            if (Snapshot is { } image)
            {
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                e.Graphics.DrawImage(image, e.AffectedBounds);
                using var tint = new Drawing.SolidBrush(Drawing.Color.FromArgb(224, Background));
                e.Graphics.FillRectangle(tint, e.AffectedBounds);
            }

            if (!HighContrast && e.AffectedBounds.Height > 0)
            {
                using var highlight = new LinearGradientBrush(e.AffectedBounds, Drawing.Color.FromArgb(30, Drawing.Color.White),
                    Drawing.Color.FromArgb(0, Drawing.Color.White), LinearGradientMode.Vertical);
                e.Graphics.FillRectangle(highlight, e.AffectedBounds);
            }
        }

        protected override void OnRenderMenuItemBackground(Forms.ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected && !e.Item.Pressed)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var geometry = new GraphicsPath();
            geometry.AddRoundedRectangle(new Drawing.Rectangle(5, 2, Math.Max(1, e.Item.Width - 10), Math.Max(1, e.Item.Height - 4)),
                new Drawing.Size(9, 9));
            using var fill = new Drawing.SolidBrush(Highlight);
            e.Graphics.FillPath(fill, geometry);
        }

        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
        {
            var selected = e.Item.Selected || e.Item.Pressed;
            e.TextColor = selected ? SelectedForeground : Foreground;
            if (e.Item.Tag is string glyph)
            {
                var scale = e.Graphics.DpiX / 96f;
                var size = Math.Max(14, (int)Math.Round(17 * scale));
                var iconLeft = (int)Math.Round(11 * scale);
                var textLeft = (int)Math.Round(35 * scale);
                Forms.TextRenderer.DrawText(e.Graphics, glyph, glyphFont, new Drawing.Rectangle(iconLeft, 0, size, e.Item.Height),
                    selected ? SelectedForeground : Muted,
                    Forms.TextFormatFlags.HorizontalCenter | Forms.TextFormatFlags.VerticalCenter | Forms.TextFormatFlags.NoPadding);
                e.TextRectangle = new Drawing.Rectangle(textLeft, 0,
                    Math.Max(1, e.Item.Width - textLeft - iconLeft), e.Item.Height);
                e.TextFormat = (e.TextFormat & ~(Forms.TextFormatFlags.HorizontalCenter | Forms.TextFormatFlags.Right | Forms.TextFormatFlags.Bottom))
                    | Forms.TextFormatFlags.VerticalCenter | Forms.TextFormatFlags.EndEllipsis;
            }

            base.OnRenderItemText(e);
        }

        protected override void OnRenderToolStripBorder(Forms.ToolStripRenderEventArgs e)
        {
            if (e.AffectedBounds.Width < 24 || e.AffectedBounds.Height < 24)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var rim = new GraphicsPath();
            rim.AddRoundedRectangle(new Drawing.Rectangle(1, 1, e.AffectedBounds.Width - 3, e.AffectedBounds.Height - 3),
                new Drawing.Size(12, 12));
            using var pen = new Drawing.Pen(Edge);
            e.Graphics.DrawPath(pen, rim);
        }

        protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
        {
            using var edge = new Drawing.Pen(Edge);
            e.Graphics.DrawLine(edge, 8, e.Item.Height / 2, e.Item.Width - 8, e.Item.Height / 2);
        }
    }
}
