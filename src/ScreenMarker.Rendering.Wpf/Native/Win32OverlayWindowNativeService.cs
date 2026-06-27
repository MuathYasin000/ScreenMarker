using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ScreenMarker.Rendering.Wpf.Native;

public sealed class Win32OverlayWindowNativeService : IOverlayWindowNativeService
{
    private const int GwlExStyle = -20;

    public void ApplyIdleOverlayStyles(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            throw new InvalidOperationException("Overlay window handle is not available.");
        }

        var current = GetWindowLongPtr(handle, GwlExStyle);
        var updated = (IntPtr)(int)OverlayWindowStyleCalculator.AddIdleOverlayStyles((OverlayWindowStyles)current.ToInt64());
        SetWindowLongPtr(handle, GwlExStyle, updated);
    }

    private static IntPtr GetWindowLongPtr(IntPtr windowHandle, int index)
    {
        return IntPtr.Size == 8
            ? NativeMethods.GetWindowLongPtr(windowHandle, index)
            : NativeMethods.GetWindowLong(windowHandle, index);
    }

    private static IntPtr SetWindowLongPtr(IntPtr windowHandle, int index, IntPtr newValue)
    {
        return IntPtr.Size == 8
            ? NativeMethods.SetWindowLongPtr(windowHandle, index, newValue)
            : NativeMethods.SetWindowLong(windowHandle, index, newValue);
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        public static extern IntPtr GetWindowLongPtr(IntPtr windowHandle, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        public static extern IntPtr SetWindowLongPtr(IntPtr windowHandle, int index, IntPtr newValue);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        public static extern IntPtr GetWindowLong(IntPtr windowHandle, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        public static extern IntPtr SetWindowLong(IntPtr windowHandle, int index, IntPtr newValue);
    }
}
