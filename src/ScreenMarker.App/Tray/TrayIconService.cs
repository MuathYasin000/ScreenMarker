using System.IO;
using DrawingIcon = System.Drawing.Icon;
using DrawingSystemIcons = System.Drawing.SystemIcons;
using Forms = System.Windows.Forms;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.Core.Application;
using ScreenMarker.Core.Settings;
using ScreenMarker.Rendering.Wpf.Input;

namespace ScreenMarker.App.Tray;

public sealed class TrayIconService : IDisposable
{
    private readonly IOverlayDrawingController _drawingController;
    private readonly ApplicationLifecycleService _lifecycle;
    private readonly AppSettingsProvider _settingsProvider;
    private Forms.NotifyIcon? _notifyIcon;
    private Forms.ContextMenuStrip? _contextMenu;
    private DrawingIcon? _trayIcon;
    private bool _disposed;

    public TrayIconService(
        IOverlayDrawingController drawingController,
        ApplicationLifecycleService lifecycle,
        AppSettingsProvider settingsProvider)
    {
        _drawingController = drawingController ?? throw new ArgumentNullException(nameof(drawingController));
        _lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
        _settingsProvider = settingsProvider ?? throw new ArgumentNullException(nameof(settingsProvider));
    }

    internal Forms.ContextMenuStrip? ContextMenu => _contextMenu;

    public void Initialize(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ThrowIfDisposed();

        if (_notifyIcon is not null)
        {
            return;
        }

        _contextMenu = new GlassTrayMenu(() => _settingsProvider.Current.Appearance.Mode);
        _contextMenu.Items.Add(CreateMenuItem("Resume Drawing", "\uE70F", (_, _) => ResumeDrawing()));
        _contextMenu.Items.Add(CreateMenuItem("Settings", "\uE713", (_, _) => _lifecycle.ShowSettingsPanel()));
        _contextMenu.Items.Add(CreateMenuItem("Clear Drawings", "\uE74D", (_, _) => _drawingController.Clear()));
        _contextMenu.Items.Add(new Forms.ToolStripSeparator());
        _contextMenu.Items.Add(CreateMenuItem("Exit", "\uE711", (_, _) => _lifecycle.RequestShutdown()));

        _trayIcon = LoadApplicationIcon();
        _notifyIcon = new Forms.NotifyIcon
        {
            ContextMenuStrip = _contextMenu,
            Icon = _trayIcon,
            Text = ScreenMarkerIdentity.DisplayName,
            Visible = true,
        };

        _notifyIcon.MouseClick += OnMouseClick;
        _notifyIcon.MouseDoubleClick += OnMouseDoubleClick;
        _lifecycle.SetTrayAvailable(isAvailable: true);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _lifecycle.SetTrayAvailable(isAvailable: false);

        if (_notifyIcon is not null)
        {
            _notifyIcon.MouseClick -= OnMouseClick;
            _notifyIcon.MouseDoubleClick -= OnMouseDoubleClick;
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }

        _trayIcon?.Dispose();
        _contextMenu?.Dispose();
        _disposed = true;
    }

    private static DrawingIcon LoadApplicationIcon()
    {
        var assetPath = Path.Combine(AppContext.BaseDirectory, "Assets", "ScreenMarker.ico");
        if (File.Exists(assetPath))
        {
            return new DrawingIcon(assetPath);
        }

        var processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath) && File.Exists(processPath))
        {
            var icon = DrawingIcon.ExtractAssociatedIcon(processPath);
            if (icon is not null)
            {
                return icon;
            }
        }

        return (DrawingIcon)DrawingSystemIcons.Application.Clone();
    }

    private static Forms.ToolStripMenuItem CreateMenuItem(string text, string glyph, EventHandler onClick)
    {
        var item = new Forms.ToolStripMenuItem(text)
        {
            AccessibleName = text,
            Tag = glyph,
            Padding = new Forms.Padding(36, 7, 16, 7),
        };
        item.Click += onClick;
        return item;
    }

    private void OnMouseClick(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button == Forms.MouseButtons.Left)
        {
            _lifecycle.RestoreMainWindow();
        }
    }

    private void OnMouseDoubleClick(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button == Forms.MouseButtons.Left)
        {
            ResumeDrawing();
        }
    }

    private void ResumeDrawing()
    {
        _drawingController.ActivateFreehand();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
