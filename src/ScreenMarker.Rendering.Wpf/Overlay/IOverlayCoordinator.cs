namespace ScreenMarker.Rendering.Wpf.Overlay;

public interface IOverlayCoordinator : IDisposable
{
    event EventHandler? WindowsChanged;

    int OverlayCount { get; }

    IReadOnlyList<OverlayWindow> Windows { get; }

    void ShowOverlays();

    void HideOverlays();

    void RefreshOverlays();
}
