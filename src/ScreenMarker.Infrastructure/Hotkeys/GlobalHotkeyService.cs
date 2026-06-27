using System.ComponentModel;
using ScreenMarker.Core.Hotkeys;

namespace ScreenMarker.Infrastructure.Hotkeys;

public sealed class GlobalHotkeyService : IGlobalHotkeyService
{
    public const int HotkeyMessage = 0x0312;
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

        UnregisterAll();

        var registeredActions = new List<string>();
        var localOnlyActions = new List<string>();
        var failures = new List<HotkeyRegistrationFailure>();

        foreach (var (actionId, gesture) in shortcuts)
        {
            if (!HotkeyVirtualKeyMapper.TryMap(gesture, out var modifiers, out var virtualKey))
            {
                localOnlyActions.Add(actionId);
                continue;
            }

            var id = _nextId++;
            if (!_nativeMethods.RegisterHotKey(windowHandle, id, modifiers, virtualKey))
            {
                var errorCode = _nativeMethods.GetLastError();
                failures.Add(new HotkeyRegistrationFailure(actionId, gesture, new Win32Exception(errorCode).Message));
                RollBack(windowHandle);
                return HotkeyRegistrationResult.Failed(failures);
            }

            _registeredById[id] = new RegisteredHotkey(windowHandle, actionId, gesture);
            registeredActions.Add(actionId);
        }

        return HotkeyRegistrationResult.Success(registeredActions, localOnlyActions);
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

    private void RollBack(IntPtr windowHandle)
    {
        foreach (var id in _registeredById.Keys.ToArray())
        {
            _nativeMethods.UnregisterHotKey(windowHandle, id);
        }

        _registeredById.Clear();
    }

    private sealed record RegisteredHotkey(IntPtr WindowHandle, string ActionId, HotkeyGesture Gesture);
}
