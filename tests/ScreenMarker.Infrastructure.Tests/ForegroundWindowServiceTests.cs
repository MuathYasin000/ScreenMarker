using ScreenMarker.Infrastructure.Windows;

namespace ScreenMarker.Infrastructure.Tests;

public sealed class ForegroundWindowServiceTests
{
    [Fact]
    public void CaptureExternalForegroundWindow_ReturnsCurrentExternalForegroundWindow()
    {
        var externalWindow = new IntPtr(20);
        var native = new FakeForegroundWindowNativeMethods
        {
            ForegroundWindow = externalWindow,
        };
        native.AddWindow(externalWindow, Environment.ProcessId + 1);
        var service = new ForegroundWindowService(native);

        var captured = service.CaptureExternalForegroundWindow();

        Assert.Equal(externalWindow, captured);
    }

    [Fact]
    public void CaptureExternalForegroundWindow_DoesNotGuessWhenOnlyScreenMarkerOwnsForeground()
    {
        var screenMarkerWindow = new IntPtr(10);
        var native = new FakeForegroundWindowNativeMethods
        {
            ForegroundWindow = screenMarkerWindow,
        };
        native.AddWindow(screenMarkerWindow, Environment.ProcessId);
        var service = new ForegroundWindowService(native);

        var captured = service.CaptureExternalForegroundWindow();

        Assert.Equal(IntPtr.Zero, captured);
    }

    [Fact]
    public void CaptureExternalForegroundWindow_PrefersRememberedWindowWhenToolbarOwnsForeground()
    {
        var screenMarkerWindow = new IntPtr(10);
        var rememberedWindow = new IntPtr(20);
        var unrelatedWindow = new IntPtr(30);
        var native = new FakeForegroundWindowNativeMethods
        {
            ForegroundWindow = screenMarkerWindow,
        };
        native.AddWindow(screenMarkerWindow, Environment.ProcessId);
        native.AddWindow(rememberedWindow, Environment.ProcessId + 1);
        native.AddWindow(unrelatedWindow, Environment.ProcessId + 2);
        var service = new ForegroundWindowService(native);

        var captured = service.CaptureExternalForegroundWindow(rememberedWindow);

        Assert.Equal(rememberedWindow, captured);
    }

    [Fact]
    public void TryRestoreForegroundWindow_RestoresOnlyAValidVisibleExternalWindow()
    {
        var externalWindow = new IntPtr(20);
        var screenMarkerWindow = new IntPtr(30);
        var staleWindow = new IntPtr(40);
        var native = new FakeForegroundWindowNativeMethods();
        native.AddWindow(externalWindow, Environment.ProcessId + 1);
        native.AddWindow(screenMarkerWindow, Environment.ProcessId);
        var service = new ForegroundWindowService(native);

        var restored = service.TryRestoreForegroundWindow(externalWindow);
        var rejectedOwnWindow = service.TryRestoreForegroundWindow(screenMarkerWindow);
        var rejectedStaleWindow = service.TryRestoreForegroundWindow(staleWindow);

        Assert.True(restored);
        Assert.False(rejectedOwnWindow);
        Assert.False(rejectedStaleWindow);
        Assert.Equal([externalWindow], native.RestoredWindows);
    }

    private sealed class FakeForegroundWindowNativeMethods : IForegroundWindowNativeMethods
    {
        private readonly Dictionary<IntPtr, WindowState> _windows = [];

        public IntPtr ForegroundWindow { get; init; }

        public List<IntPtr> RestoredWindows { get; } = [];

        public void AddWindow(IntPtr handle, int processId, bool isVisible = true, bool isMinimized = false)
        {
            _windows[handle] = new WindowState(processId, isVisible, isMinimized);
        }

        public IntPtr GetForegroundWindow() => ForegroundWindow;

        public int GetWindowProcessId(IntPtr windowHandle) => _windows[windowHandle].ProcessId;

        public bool IsWindow(IntPtr windowHandle) => _windows.ContainsKey(windowHandle);

        public bool IsWindowVisible(IntPtr windowHandle) => _windows[windowHandle].IsVisible;

        public bool IsWindowMinimized(IntPtr windowHandle) => _windows[windowHandle].IsMinimized;

        public bool SetForegroundWindow(IntPtr windowHandle)
        {
            RestoredWindows.Add(windowHandle);
            return true;
        }

        private sealed record WindowState(int ProcessId, bool IsVisible, bool IsMinimized);
    }
}
