using System.ComponentModel;
using ScreenMarker.Core.Hotkeys;

namespace ScreenMarker.Infrastructure.Hotkeys;

public sealed class GlobalHotkeyService : IGlobalHotkeyService
{
    public const int HotkeyMessage = 0x0312;
    private const uint AltModifier = 0x0001;
    private const uint NoRepeatModifier = 0x4000;
    private const uint EscapeVirtualKey = 0x1B;
    private readonly IGlobalHotkeyNativeMethods _nativeMethods;
    private readonly Dictionary<int, RegisteredHotkey> _registeredById = [];
    private IntPtr _registrationWindowHandle;
    private string? _escapeActionId;
    private bool _escapeHotkeyCaptureEnabled;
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
        _registrationWindowHandle = windowHandle;
        _escapeActionId = null;

        var registeredActions = new List<string>();
        var localOnlyActions = new List<string>();
        var failures = new List<HotkeyRegistrationFailure>();

        foreach (var (actionId, gesture) in shortcuts)
        {
            if (!HotkeyVirtualKeyMapper.TryMap(gesture, out var modifiers, out var virtualKey))
            {
                localOnlyActions.Add(actionId);
                if (gesture.Key == HotkeyKey.Escape)
                {
                    _escapeActionId = actionId;
                }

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
                virtualKey,
                IsScopedEscape: false);
            registeredActions.Add(actionId);
        }

        RegisterScopedEscapeHotkeys();

        return HotkeyRegistrationResult.Completed(registeredActions, localOnlyActions, failures);
    }

    public void SetEscapeHotkeyCaptureEnabled(bool isEnabled)
    {
        if (_escapeHotkeyCaptureEnabled == isEnabled)
        {
            return;
        }

        _escapeHotkeyCaptureEnabled = isEnabled;
        if (isEnabled)
        {
            RegisterScopedEscapeHotkeys();
        }
        else
        {
            UnregisterScopedEscapeHotkeys();
        }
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
        _escapeHotkeyCaptureEnabled = false;
        _escapeActionId = null;
        _registrationWindowHandle = IntPtr.Zero;
        UnregisterRegistrations();
    }

    private void RegisterScopedEscapeHotkeys()
    {
        if (!_escapeHotkeyCaptureEnabled || _escapeActionId is null)
        {
            return;
        }

        RegisterScopedEscapeHotkey(NoRepeatModifier);
        RegisterScopedEscapeHotkey(AltModifier | NoRepeatModifier);
    }

    private void RegisterScopedEscapeHotkey(uint modifiers)
    {
        if (_registeredById.Values.Any(registration =>
                registration.NativeModifiers == modifiers
                && registration.VirtualKey == EscapeVirtualKey))
        {
            return;
        }

        var id = _nextId++;
        if (!_nativeMethods.RegisterHotKey(_registrationWindowHandle, id, modifiers, EscapeVirtualKey))
        {
            return;
        }

        _registeredById[id] = new RegisteredHotkey(
            _registrationWindowHandle,
            _escapeActionId!,
            modifiers,
            EscapeVirtualKey,
            IsScopedEscape: true);
    }

    private void UnregisterScopedEscapeHotkeys()
    {
        foreach (var (id, registration) in _registeredById.Where(item => item.Value.IsScopedEscape).ToArray())
        {
            _nativeMethods.UnregisterHotKey(registration.WindowHandle, id);
            _registeredById.Remove(id);
        }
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
        uint VirtualKey,
        bool IsScopedEscape);
}
