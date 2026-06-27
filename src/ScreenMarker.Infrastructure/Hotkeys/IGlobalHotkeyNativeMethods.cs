namespace ScreenMarker.Infrastructure.Hotkeys;

public interface IGlobalHotkeyNativeMethods
{
    bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey);

    bool UnregisterHotKey(IntPtr windowHandle, int id);

    int GetLastError();
}
