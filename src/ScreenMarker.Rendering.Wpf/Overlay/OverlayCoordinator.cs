using Microsoft.Win32;
using ScreenMarker.Rendering.Wpf.Monitors;
using ScreenMarker.Rendering.Wpf.Native;
using WpfApplication = System.Windows.Application;

namespace ScreenMarker.Rendering.Wpf.Overlay;

public sealed class OverlayCoordinator : IOverlayCoordinator
{
    private readonly IMonitorEnumerator _monitorEnumerator;
    private readonly IOverlayWindowNativeService _nativeService;
    private readonly List<OverlayWindow> _windows = [];
    private bool _disposed;

    public OverlayCoordinator(IMonitorEnumerator monitorEnumerator, IOverlayWindowNativeService nativeService)
    {
        _monitorEnumerator = monitorEnumerator;
        _nativeService = nativeService;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    public event EventHandler? WindowsChanged;

    public int OverlayCount => _windows.Count;

    public IReadOnlyList<OverlayWindow> Windows => _windows;

    public void ShowOverlays()
    {
        ThrowIfDisposed();

        if (_windows.Count == 0)
        {
            RefreshOverlays();
        }

        foreach (var window in _windows)
        {
            if (!window.IsVisible)
            {
                window.Show();
            }
        }
    }

    public void HideOverlays()
    {
        foreach (var window in _windows)
        {
            window.Hide();
        }
    }

    public void RefreshOverlays()
    {
        ThrowIfDisposed();
        CloseWindows();

        foreach (var monitor in _monitorEnumerator.GetMonitors())
        {
            _windows.Add(new OverlayWindow(monitor, _nativeService));
        }

        WindowsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        CloseWindows();
        _disposed = true;
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        RefreshAndShowOverlaysOnDispatcher();
    }

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            RefreshAndShowOverlaysOnDispatcher();
        }
    }

    private void RefreshAndShowOverlaysOnDispatcher()
    {
        if (_disposed)
        {
            return;
        }

        var dispatcher = WpfApplication.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            _ = dispatcher.BeginInvoke(RefreshAndShowOverlaysIfAlive);
            return;
        }

        RefreshAndShowOverlaysIfAlive();
    }

    private void RefreshAndShowOverlaysIfAlive()
    {
        if (_disposed)
        {
            return;
        }

        RefreshOverlays();
        ShowOverlays();
    }

    private void CloseWindows()
    {
        foreach (var window in _windows)
        {
            window.Close();
        }

        _windows.Clear();
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
