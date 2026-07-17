using System.Runtime.InteropServices;

namespace ScreenMarker.Infrastructure.Hotkeys;

public sealed class EscapeKeyCaptureService : IEscapeKeyCaptureService
{
    private const int ActionCode = 0;
    private const int EscapeVirtualKey = 0x1B;
    private const int KeyDownMessage = 0x0100;
    private const int KeyUpMessage = 0x0101;
    private const int SystemKeyDownMessage = 0x0104;
    private const int SystemKeyUpMessage = 0x0105;

    private readonly ILowLevelKeyboardHookNativeMethods _nativeMethods;
    private readonly LowLevelKeyboardHookCallback _callback;
    private IntPtr _hookHandle;
    private bool _escapeKeyDown;
    private bool _uninstallAfterEscapeKeyUp;
    private bool _disposed;

    public EscapeKeyCaptureService(ILowLevelKeyboardHookNativeMethods nativeMethods)
    {
        _nativeMethods = nativeMethods ?? throw new ArgumentNullException(nameof(nativeMethods));
        _callback = OnKeyboardInput;
    }

    public event EventHandler? EscapePressed;

    public bool IsEnabled { get; private set; }

    public bool TrySetEnabled(bool isEnabled)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (IsEnabled == isEnabled)
        {
            return true;
        }

        if (isEnabled)
        {
            if (_hookHandle != IntPtr.Zero)
            {
                _uninstallAfterEscapeKeyUp = false;
                IsEnabled = true;
                return true;
            }

            _hookHandle = _nativeMethods.InstallHook(_callback);
            if (_hookHandle == IntPtr.Zero)
            {
                return false;
            }

            IsEnabled = true;
            return true;
        }

        IsEnabled = false;
        if (_escapeKeyDown)
        {
            _uninstallAfterEscapeKeyUp = true;
            return true;
        }

        UninstallHook();
        return true;
    }

    private IntPtr OnKeyboardInput(int code, IntPtr message, IntPtr data)
    {
        if (code < ActionCode || data == IntPtr.Zero || Marshal.ReadInt32(data) != EscapeVirtualKey)
        {
            return _nativeMethods.CallNextHook(_hookHandle, code, message, data);
        }

        var messageId = message.ToInt32();
        if (messageId is KeyDownMessage or SystemKeyDownMessage)
        {
            if (!_escapeKeyDown)
            {
                _escapeKeyDown = true;
                if (IsEnabled)
                {
                    try
                    {
                        EscapePressed?.Invoke(this, EventArgs.Empty);
                    }
                    catch
                    {
                        // Native hook callbacks must never allow managed exceptions to cross the Win32 boundary.
                    }
                }
            }

            return new IntPtr(1);
        }

        if (messageId is KeyUpMessage or SystemKeyUpMessage)
        {
            var shouldSuppress = _escapeKeyDown || _uninstallAfterEscapeKeyUp;
            _escapeKeyDown = false;
            if (_uninstallAfterEscapeKeyUp)
            {
                _uninstallAfterEscapeKeyUp = false;
                UninstallHook();
            }

            if (shouldSuppress)
            {
                return new IntPtr(1);
            }
        }

        return _nativeMethods.CallNextHook(_hookHandle, code, message, data);
    }

    private void UninstallHook()
    {
        if (_hookHandle == IntPtr.Zero)
        {
            return;
        }

        _nativeMethods.UninstallHook(_hookHandle);
        _hookHandle = IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        IsEnabled = false;
        _escapeKeyDown = false;
        _uninstallAfterEscapeKeyUp = false;
        UninstallHook();
        _disposed = true;
    }
}
