using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ScreenMarker.App.Native;

internal static class WindowZOrderService
{
    private static readonly IntPtr HwndTopmost = new(-1);
    private static readonly IntPtr HwndNoZOrderChange = IntPtr.Zero;
    private const int ExtendedWindowStyleIndex = -20;
    private const long ExtendedStyleTransparent = 0x00000020;
    private const long ExtendedStyleNoActivate = 0x08000000;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;
    private const uint SwpShowWindow = 0x0040;

    public static void SetActivationEnabled(Window window, bool isEnabled) =>
        SetExtendedStyle(window, ExtendedStyleNoActivate, enabled: !isEnabled);

    public static void SetPointerPassthrough(Window window, bool enabled) =>
        SetExtendedStyle(window, ExtendedStyleTransparent, enabled);

    private static void SetExtendedStyle(Window window, long flag, bool enabled)
    {
        ArgumentNullException.ThrowIfNull(window);

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        var currentStyle = GetWindowLongPtr(handle, ExtendedWindowStyleIndex).ToInt64();
        var targetStyle = enabled ? currentStyle | flag : currentStyle & ~flag;
        if (targetStyle == currentStyle)
        {
            return;
        }

        _ = SetWindowLongPtr(handle, ExtendedWindowStyleIndex, new IntPtr(targetStyle));
        _ = SetWindowPos(
            handle,
            HwndNoZOrderChange,
            x: 0,
            y: 0,
            cx: 0,
            cy: 0,
            SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpFrameChanged);
    }

    public static void PlaceTopmostNoActivate(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        _ = SetWindowPos(
            handle,
            HwndTopmost,
            x: 0,
            y: 0,
            cx: 0,
            cy: 0,
            SwpNoMove | SwpNoSize | SwpNoActivate | SwpShowWindow);
    }

    public static void MoveWithoutActivation(Window window, System.Drawing.Rectangle bounds)
    {
        var handle = new WindowInteropHelper(window).EnsureHandle();
        _ = SetWindowPos(handle, HwndNoZOrderChange, bounds.X, bounds.Y, bounds.Width, bounds.Height,
            SwpNoZOrder | SwpNoActivate);
    }

    private static IntPtr GetWindowLongPtr(IntPtr windowHandle, int index)
    {
        return IntPtr.Size == 8
            ? GetWindowLongPtr64(windowHandle, index)
            : GetWindowLong32(windowHandle, index);
    }

    private static IntPtr SetWindowLongPtr(IntPtr windowHandle, int index, IntPtr newValue)
    {
        return IntPtr.Size == 8
            ? SetWindowLongPtr64(windowHandle, index, newValue)
            : SetWindowLong32(windowHandle, index, newValue);
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr windowHandle, int index);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern IntPtr GetWindowLong32(IntPtr windowHandle, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr64(IntPtr windowHandle, int index, IntPtr newValue);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern IntPtr SetWindowLong32(IntPtr windowHandle, int index, IntPtr newValue);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int cx,
        int cy,
        uint uFlags);
}
