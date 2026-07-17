namespace ScreenMarker.Infrastructure.Windows;

public interface IForegroundWindowService
{
    IntPtr CaptureExternalForegroundWindow(IntPtr preferredWindowHandle = default);

    bool IsRestorableExternalWindow(IntPtr windowHandle);

    bool TryRestoreForegroundWindow(IntPtr windowHandle);
}
