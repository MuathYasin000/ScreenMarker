using System.Runtime.InteropServices;

namespace ScreenMarker.Infrastructure.Hotkeys;

[UnmanagedFunctionPointer(CallingConvention.Winapi)]
public delegate IntPtr LowLevelKeyboardHookCallback(int code, IntPtr message, IntPtr data);

public interface ILowLevelKeyboardHookNativeMethods
{
    IntPtr InstallHook(LowLevelKeyboardHookCallback callback);

    bool UninstallHook(IntPtr hookHandle);

    IntPtr CallNextHook(IntPtr hookHandle, int code, IntPtr message, IntPtr data);
}
