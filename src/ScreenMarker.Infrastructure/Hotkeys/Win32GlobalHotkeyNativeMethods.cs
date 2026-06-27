using System.Runtime.InteropServices;

namespace ScreenMarker.Infrastructure.Hotkeys;

public sealed class Win32GlobalHotkeyNativeMethods : IGlobalHotkeyNativeMethods
{
    public bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey)
    {
        return NativeMethods.RegisterHotKey(windowHandle, id, modifiers, virtualKey);
    }

    public bool UnregisterHotKey(IntPtr windowHandle, int id)
    {
        return NativeMethods.UnregisterHotKey(windowHandle, id);
    }

    public int GetLastError()
    {
        return Marshal.GetLastPInvokeError();
    }

    private static partial class NativeMethods
    {
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    }
}
