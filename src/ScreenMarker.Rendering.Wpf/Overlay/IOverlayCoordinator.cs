namespace ScreenMarker.Rendering.Wpf.Overlay;

public interface IOverlayCoordinator : IDisposable
{
    int OverlayCount { get; }

    void ShowOverlays();

    void HideOverlays();

    void RefreshOverlays();
}
