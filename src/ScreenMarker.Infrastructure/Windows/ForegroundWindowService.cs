namespace ScreenMarker.Infrastructure.Windows;

public sealed class ForegroundWindowService : IForegroundWindowService
{
    private readonly IForegroundWindowNativeMethods _nativeMethods;
    private readonly int _currentProcessId;

    public ForegroundWindowService(IForegroundWindowNativeMethods nativeMethods)
    {
        _nativeMethods = nativeMethods ?? throw new ArgumentNullException(nameof(nativeMethods));
        _currentProcessId = Environment.ProcessId;
    }

    public IntPtr CaptureExternalForegroundWindow(IntPtr preferredWindowHandle = default)
    {
        var foregroundWindow = _nativeMethods.GetForegroundWindow();
        if (IsRestorableExternalWindow(foregroundWindow))
        {
            return foregroundWindow;
        }

        if (IsRestorableExternalWindow(preferredWindowHandle))
        {
            return preferredWindowHandle;
        }

        return IntPtr.Zero;
    }

    public bool TryRestoreForegroundWindow(IntPtr windowHandle)
    {
        return IsRestorableExternalWindow(windowHandle)
            && _nativeMethods.SetForegroundWindow(windowHandle);
    }

    public bool IsRestorableExternalWindow(IntPtr windowHandle)
    {
        return windowHandle != IntPtr.Zero
            && _nativeMethods.IsWindow(windowHandle)
            && _nativeMethods.IsWindowVisible(windowHandle)
            && !_nativeMethods.IsWindowMinimized(windowHandle)
            && _nativeMethods.GetWindowProcessId(windowHandle) != _currentProcessId;
    }
}
