using System.ComponentModel;
using ScreenMarker.Core.Hotkeys;

namespace ScreenMarker.Infrastructure.Hotkeys;

public sealed class GlobalHotkeyService : IGlobalHotkeyService
{
    public const int HotkeyMessage = 0x0312;
    private const uint NoRepeatModifier = 0x4000;
    private readonly IGlobalHotkeyNativeMethods _nativeMethods;
    private readonly Dictionary<int, RegisteredHotkey> _registeredById = [];
    private int _nextId = 0x5100;

    public GlobalHotkeyService(IGlobalHotkeyNativeMethods nativeMethods)
    {
        _nativeMethods = nativeMethods;
    }

    public event EventHandler<HotkeyPressedEventArgs>? HotkeyPressed;

    public HotkeyRegistrationResult ApplyShortcuts(IntPtr windowHandle, IReadOnlyDictionary<string, HotkeyGesture> shortcuts)
    {
        ArgumentNullException.ThrowIfNull(shortcuts);

        var conflicts = ShortcutConflictDetector.DetectInternalConflicts(shortcuts);
        if (conflicts.Count > 0)
        {
            return HotkeyRegistrationResult.Failed(
                conflicts
                    .Select(conflict => new HotkeyRegistrationFailure(conflict.SecondActionId, conflict.Gesture, $"Duplicate shortcut also assigned to '{conflict.FirstActionId}'."))
                    .ToArray());
        }

        UnregisterRegistrations();

        var registeredActions = new List<string>();
        var localOnlyActions = new List<string>();
        var failures = new List<HotkeyRegistrationFailure>();

        foreach (var (actionId, gesture) in shortcuts)
        {
            if (gesture.IsRetired || !HotkeyVirtualKeyMapper.TryMap(gesture, out var modifiers, out var virtualKey))
            {
                localOnlyActions.Add(actionId);
                continue;
            }

            modifiers |= NoRepeatModifier;
            var id = _nextId++;
            if (!_nativeMethods.RegisterHotKey(windowHandle, id, modifiers, virtualKey))
            {
                var errorCode = _nativeMethods.GetLastError();
                failures.Add(new HotkeyRegistrationFailure(actionId, gesture, new Win32Exception(errorCode).Message));
                continue;
            }

            _registeredById[id] = new RegisteredHotkey(
                windowHandle,
                actionId,
                modifiers,
                virtualKey);
            registeredActions.Add(actionId);
        }

        return HotkeyRegistrationResult.Completed(registeredActions, localOnlyActions, failures);
    }

    public bool TryHandleHotkeyMessage(int message, IntPtr hotkeyId)
    {
        if (message != HotkeyMessage || !_registeredById.TryGetValue(hotkeyId.ToInt32(), out var registration))
        {
            return false;
        }

        HotkeyPressed?.Invoke(this, new HotkeyPressedEventArgs(registration.ActionId));
        return true;
    }

    public void UnregisterAll()
    {
        UnregisterRegistrations();
    }

    private void UnregisterRegistrations()
    {
        foreach (var (id, registration) in _registeredById.ToArray())
        {
            _nativeMethods.UnregisterHotKey(registration.WindowHandle, id);
        }

        _registeredById.Clear();
    }

    public void Dispose()
    {
        UnregisterAll();
    }

    private sealed record RegisteredHotkey(
        IntPtr WindowHandle,
        string ActionId,
        uint NativeModifiers,
        uint VirtualKey);
}
