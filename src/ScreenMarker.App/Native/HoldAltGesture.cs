using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace ScreenMarker.App.Native;

internal sealed class HoldAltGesture : IDisposable
{
    private const int KeyboardHook = 13;
    private const int LeftAlt = 0xA4;
    private const int Alt = 0x12;
    private const int Escape = 0x1B;
    private const uint KeyUp = 0x80;
    private const uint ExtendedKey = 0x01;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _timer;
    private readonly KeyboardCallback _callback;
    private nint _hook;
    private bool _held;
    private bool _presented;

    public HoldAltGesture(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _callback = OnKeyboard;
        _timer = new DispatcherTimer(DispatcherPriority.Input, dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(150),
        };
        _timer.Tick += OnHoldElapsed;
    }

    public event EventHandler? HoldStarted;
    public event EventHandler? HoldEnded;
    public event EventHandler? EscapePressed;

    public bool Start()
    {
        if (_hook == 0)
        {
            _hook = SetWindowsHookExW(KeyboardHook, _callback, GetModuleHandleW(null), 0);
        }

        return _hook != 0;
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= OnHoldElapsed;
        if (_hook != 0)
        {
            _ = UnhookWindowsHookEx(_hook);
            _hook = 0;
        }
    }

    private void OnHoldElapsed(object? sender, EventArgs e)
    {
        _timer.Stop();
        _presented = true;
        HoldStarted?.Invoke(this, EventArgs.Empty);
    }

    private nint OnKeyboard(int code, nint message, nint data)
    {
        if (code >= 0)
        {
            var input = Marshal.PtrToStructure<KeyboardInput>(data);
            var released = (input.Flags & KeyUp) != 0;
            var leftAlt = input.VirtualKey == LeftAlt || input.VirtualKey == Alt && (input.Flags & ExtendedKey) == 0;
            if (leftAlt)
            {
                if (released)
                {
                    _held = false;
                    EndHold();
                }
                else if (!_held)
                {
                    _held = true;
                    if (!IsDown(0x10) && !IsDown(0x11) && !IsDown(0x5B) && !IsDown(0x5C))
                    {
                        _timer.Start();
                    }
                }
            }
            else if (!released)
            {
                if (_held)
                {
                    EndHold();
                }

                if (input.VirtualKey == Escape)
                {
                    _ = _dispatcher.BeginInvoke(DispatcherPriority.Input, () => EscapePressed?.Invoke(this, EventArgs.Empty));
                }
            }
        }

        return CallNextHookEx(0, code, message, data);
    }

    private void EndHold()
    {
        _timer.Stop();
        if (_presented)
        {
            _presented = false;
            _ = _dispatcher.BeginInvoke(DispatcherPriority.Input, () => HoldEnded?.Invoke(this, EventArgs.Empty));
        }
    }

    private static bool IsDown(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public uint VirtualKey;
        public uint ScanCode;
        public uint Flags;
        public uint Time;
        public nuint ExtraInfo;
    }

    private delegate nint KeyboardCallback(int code, nint message, nint data);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SetWindowsHookExW(int hookId, KeyboardCallback callback, nint module, uint threadId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    private static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandleW(string? name);
}