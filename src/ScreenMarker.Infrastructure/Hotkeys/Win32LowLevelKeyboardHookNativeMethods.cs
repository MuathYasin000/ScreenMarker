using System.Runtime.InteropServices;

namespace ScreenMarker.Infrastructure.Hotkeys;

public sealed class Win32LowLevelKeyboardHookNativeMethods : ILowLevelKeyboardHookNativeMethods
{
    private const int LowLevelKeyboardHook = 13;

    public IntPtr InstallHook(LowLevelKeyboardHookCallback callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        return NativeMethods.SetWindowsHookEx(
            LowLevelKeyboardHook,
            callback,
            NativeMethods.GetModuleHandle(null),
            0);
    }

    public bool UninstallHook(IntPtr hookHandle)
    {
        return NativeMethods.UnhookWindowsHookEx(hookHandle);
    }

    public IntPtr CallNextHook(IntPtr hookHandle, int code, IntPtr message, IntPtr data)
    {
        return NativeMethods.CallNextHookEx(hookHandle, code, message, data);
    }

    private static class NativeMethods
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string? moduleName);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(
            int hookType,
            LowLevelKeyboardHookCallback callback,
            IntPtr moduleHandle,
            uint threadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hookHandle);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(
            IntPtr hookHandle,
            int code,
            IntPtr message,
            IntPtr data);
    }
}
