using System.Runtime.InteropServices;

namespace ScreenMarker.Infrastructure.Windows;

public sealed class Win32ForegroundWindowNativeMethods : IForegroundWindowNativeMethods
{
    public IntPtr GetForegroundWindow()
    {
        return NativeMethods.GetForegroundWindow();
    }

    public int GetWindowProcessId(IntPtr windowHandle)
    {
        _ = NativeMethods.GetWindowThreadProcessId(windowHandle, out var processId);
        return unchecked((int)processId);
    }

    public bool IsWindow(IntPtr windowHandle)
    {
        return NativeMethods.IsWindow(windowHandle);
    }

    public bool IsWindowVisible(IntPtr windowHandle)
    {
        return NativeMethods.IsWindowVisible(windowHandle);
    }

    public bool IsWindowMinimized(IntPtr windowHandle)
    {
        return NativeMethods.IsIconic(windowHandle);
    }

    public bool SetForegroundWindow(IntPtr windowHandle)
    {
        return NativeMethods.SetForegroundWindow(windowHandle);
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr windowHandle, out uint processId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindow(IntPtr windowHandle);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsWindowVisible(IntPtr windowHandle);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool IsIconic(IntPtr windowHandle);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SetForegroundWindow(IntPtr windowHandle);
    }
}
