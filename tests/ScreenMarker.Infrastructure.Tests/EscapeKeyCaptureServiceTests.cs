using System.Runtime.InteropServices;
using ScreenMarker.Infrastructure.Hotkeys;

namespace ScreenMarker.Infrastructure.Tests;

public sealed class EscapeKeyCaptureServiceTests
{
    [Fact]
    public void Capture_SuppressesEscapeWithoutRepeatsAndDefersCleanupUntilKeyUp()
    {
        var native = new FakeLowLevelKeyboardHookNativeMethods();
        using var service = new EscapeKeyCaptureService(native);
        var pressCount = 0;
        service.EscapePressed += (_, _) => pressCount++;

        Assert.True(service.TrySetEnabled(true));
        Assert.True(service.IsEnabled);
        Assert.Equal(new IntPtr(99), native.SendKey(0x41, 0x0100));
        Assert.Equal(new IntPtr(1), native.SendKey(0x1B, 0x0104));
        Assert.Equal(new IntPtr(1), native.SendKey(0x1B, 0x0104));
        Assert.Equal(1, pressCount);

        Assert.True(service.TrySetEnabled(false));
        Assert.False(service.IsEnabled);
        Assert.Empty(native.UninstalledHandles);

        Assert.Equal(new IntPtr(1), native.SendKey(0x1B, 0x0105));
        Assert.Equal([new IntPtr(42)], native.UninstalledHandles);
        Assert.Equal(1, native.CallNextCount);
    }

    [Fact]
    public void Capture_LeavesDisabledWhenNativeHookInstallationFails()
    {
        var native = new FakeLowLevelKeyboardHookNativeMethods { FailInstall = true };
        using var service = new EscapeKeyCaptureService(native);

        var enabled = service.TrySetEnabled(true);

        Assert.False(enabled);
        Assert.False(service.IsEnabled);
        Assert.Equal(1, native.InstallCount);
    }

    [Fact]
    public void Capture_ReusesPendingHookWhenReenabledBeforeEscapeKeyUp()
    {
        var native = new FakeLowLevelKeyboardHookNativeMethods();
        using var service = new EscapeKeyCaptureService(native);
        service.TrySetEnabled(true);
        native.SendKey(0x1B, 0x0100);
        service.TrySetEnabled(false);

        Assert.True(service.TrySetEnabled(true));
        Assert.Equal(1, native.InstallCount);

        native.SendKey(0x1B, 0x0101);
        Assert.Empty(native.UninstalledHandles);

        service.TrySetEnabled(false);
        Assert.Equal([new IntPtr(42)], native.UninstalledHandles);
    }

    [Fact]
    public void Dispose_UninstallsActiveHookEvenWhileEscapeIsDown()
    {
        var native = new FakeLowLevelKeyboardHookNativeMethods();
        var service = new EscapeKeyCaptureService(native);
        service.TrySetEnabled(true);
        native.SendKey(0x1B, 0x0100);

        service.Dispose();

        Assert.Equal([new IntPtr(42)], native.UninstalledHandles);
    }

    private sealed class FakeLowLevelKeyboardHookNativeMethods : ILowLevelKeyboardHookNativeMethods
    {
        private LowLevelKeyboardHookCallback? _callback;

        public bool FailInstall { get; init; }

        public int InstallCount { get; private set; }

        public int CallNextCount { get; private set; }

        public List<IntPtr> UninstalledHandles { get; } = [];

        public IntPtr InstallHook(LowLevelKeyboardHookCallback callback)
        {
            InstallCount++;
            _callback = callback;
            return FailInstall ? IntPtr.Zero : new IntPtr(42);
        }

        public bool UninstallHook(IntPtr hookHandle)
        {
            UninstalledHandles.Add(hookHandle);
            return true;
        }

        public IntPtr CallNextHook(IntPtr hookHandle, int code, IntPtr message, IntPtr data)
        {
            CallNextCount++;
            return new IntPtr(99);
        }

        public IntPtr SendKey(int virtualKey, int message)
        {
            Assert.NotNull(_callback);
            var data = Marshal.AllocHGlobal(sizeof(int));
            try
            {
                Marshal.WriteInt32(data, virtualKey);
                return _callback(0, new IntPtr(message), data);
            }
            finally
            {
                Marshal.FreeHGlobal(data);
            }
        }
    }
}
