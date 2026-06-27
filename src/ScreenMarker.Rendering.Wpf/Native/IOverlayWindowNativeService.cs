using System.Windows;

namespace ScreenMarker.Rendering.Wpf.Native;

public interface IOverlayWindowNativeService
{
    void ApplyIdleOverlayStyles(Window window);

    void ApplyInteractiveOverlayStyles(Window window);
}
