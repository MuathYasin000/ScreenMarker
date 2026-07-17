using ScreenMarker.Core.Hotkeys;

namespace ScreenMarker.Infrastructure.Hotkeys;

public interface IGlobalHotkeyService : IDisposable
{
    event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

    HotkeyRegistrationResult ApplyShortcuts(IntPtr windowHandle, IReadOnlyDictionary<string, HotkeyGesture> shortcuts);

    void SetEscapeHotkeyCaptureEnabled(bool isEnabled);

    bool TryHandleHotkeyMessage(int message, IntPtr hotkeyId);

    void UnregisterAll();
}
