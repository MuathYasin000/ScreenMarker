namespace ScreenMarker.Infrastructure.Windows;

public interface IForegroundWindowNativeMethods
{
    IntPtr GetForegroundWindow();

    int GetWindowProcessId(IntPtr windowHandle);

    bool IsWindow(IntPtr windowHandle);

    bool IsWindowVisible(IntPtr windowHandle);

    bool IsWindowMinimized(IntPtr windowHandle);

    bool SetForegroundWindow(IntPtr windowHandle);
}
