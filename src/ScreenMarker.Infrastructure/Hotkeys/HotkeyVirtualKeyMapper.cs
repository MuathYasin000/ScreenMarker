using ScreenMarker.Core.Hotkeys;

namespace ScreenMarker.Infrastructure.Hotkeys;

public static class HotkeyVirtualKeyMapper
{
    public static bool TryMap(HotkeyGesture gesture, out uint modifiers, out uint virtualKey)
    {
        modifiers = ToNativeModifiers(gesture.Modifiers);
        virtualKey = ToVirtualKey(gesture.Key);
        return gesture.IsGlobal && virtualKey != 0;
    }

    private static uint ToNativeModifiers(HotkeyModifiers modifiers)
    {
        uint native = 0;

        if (modifiers.HasFlag(HotkeyModifiers.Alt))
        {
            native |= 0x0001;
        }

        if (modifiers.HasFlag(HotkeyModifiers.Control))
        {
            native |= 0x0002;
        }

        if (modifiers.HasFlag(HotkeyModifiers.Shift))
        {
            native |= 0x0004;
        }

        if (modifiers.HasFlag(HotkeyModifiers.Windows))
        {
            native |= 0x0008;
        }

        return native;
    }

    private static uint ToVirtualKey(HotkeyKey key)
    {
        if (key is >= HotkeyKey.A and <= HotkeyKey.Z)
        {
            return (uint)('A' + (key - HotkeyKey.A));
        }

        if (key is >= HotkeyKey.D0 and <= HotkeyKey.D9)
        {
            return (uint)('0' + (key - HotkeyKey.D0));
        }

        if (key is >= HotkeyKey.NumPad0 and <= HotkeyKey.NumPad9)
        {
            return (uint)(0x60 + (key - HotkeyKey.NumPad0));
        }

        if (key is >= HotkeyKey.F1 and <= HotkeyKey.F12)
        {
            return (uint)(0x70 + (key - HotkeyKey.F1));
        }

        return key == HotkeyKey.Escape ? 0x1Bu : 0u;
    }
}
