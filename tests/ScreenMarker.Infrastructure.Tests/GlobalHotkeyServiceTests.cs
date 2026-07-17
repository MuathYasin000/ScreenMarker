using ScreenMarker.Core.Hotkeys;
using ScreenMarker.Core.Settings;
using ScreenMarker.Core.Tools;
using ScreenMarker.Infrastructure.Hotkeys;

namespace ScreenMarker.Infrastructure.Tests;

public sealed class GlobalHotkeyServiceTests
{
    [Fact]
    public void ApplyShortcuts_RejectsInternalDuplicatesBeforeNativeRegistration()
    {
        var native = new FakeHotkeyNativeMethods();
        var service = new GlobalHotkeyService(native);
        var shortcuts = new Dictionary<string, HotkeyGesture>
        {
            [ToolIds.Freehand] = HotkeyGesture.Parse("Alt+D"),
            [ToolIds.Line] = HotkeyGesture.Parse("Alt+D"),
        };

        var result = service.ApplyShortcuts(new IntPtr(123), shortcuts);

        Assert.False(result.Succeeded);
        Assert.Empty(native.RegisteredIds);
        Assert.NotEmpty(result.Failures);
    }

    [Fact]
    public void ApplyShortcuts_KeepsSuccessfulRegistrationsWhenNativeRegistrationFails()
    {
        var native = new FakeHotkeyNativeMethods { FailOnRegisterCall = 2 };
        var service = new GlobalHotkeyService(native);
        var shortcuts = new Dictionary<string, HotkeyGesture>
        {
            [ToolIds.Freehand] = HotkeyGesture.Parse("Alt+D"),
            [ToolIds.Line] = HotkeyGesture.Parse("Alt+S"),
        };

        var result = service.ApplyShortcuts(new IntPtr(123), shortcuts);

        Assert.False(result.Succeeded);
        Assert.Single(native.RegisteredIds);
        Assert.Empty(native.UnregisteredIds);
        Assert.Contains(ToolIds.Freehand, result.RegisteredActionIds);
        Assert.Contains(result.Failures, failure => failure.ActionId == ToolIds.Line);
    }

    [Fact]
    public void ApplyShortcuts_TreatsEscapeAsLocalOnly()
    {
        var native = new FakeHotkeyNativeMethods();
        var service = new GlobalHotkeyService(native);

        var result = service.ApplyShortcuts(new IntPtr(123), AppSettings.CreateDefaultShortcuts());

        Assert.True(result.Succeeded, string.Join(Environment.NewLine, result.Failures.Select(failure => failure.Message)));
        Assert.Contains(ToolIds.Eraser, result.RegisteredActionIds);
        Assert.Contains(ToolIds.ExitDrawingMode, result.LocalOnlyActionIds);
        Assert.DoesNotContain(ToolIds.ExitDrawingMode, result.RegisteredActionIds);
    }

    [Fact]
    public void ApplyShortcuts_RegistersGlobalHotkeysWithoutKeyRepeat()
    {
        var native = new FakeHotkeyNativeMethods();
        var service = new GlobalHotkeyService(native);

        service.ApplyShortcuts(IntPtr.Zero, new Dictionary<string, HotkeyGesture>
        {
            [ToolIds.Clear] = HotkeyGesture.Parse("Alt+C"),
        });

        var registration = Assert.Single(native.ActiveRegistrations.Values);
        Assert.Equal(0x4001u, registration.Modifiers);
        Assert.Equal((uint)'C', registration.VirtualKey);
    }

    [Fact]
    public void SetEscapeHotkeyCaptureEnabled_RegistersImmediateEscapeAndAltEscapeOnlyWhileActive()
    {
        var native = new FakeHotkeyNativeMethods();
        var service = new GlobalHotkeyService(native);
        service.ApplyShortcuts(IntPtr.Zero, AppSettings.CreateDefaultShortcuts());
        var actionIds = new List<string>();
        service.HotkeyPressed += (_, args) => actionIds.Add(args.ActionId);

        service.SetEscapeHotkeyCaptureEnabled(true);

        var escapeRegistrations = native.ActiveRegistrations
            .Where(item => item.Value.VirtualKey == 0x1B)
            .ToArray();
        Assert.Equal(2, escapeRegistrations.Length);
        Assert.Contains(escapeRegistrations, item => item.Value.Modifiers == 0x4000u);
        Assert.Contains(escapeRegistrations, item => item.Value.Modifiers == 0x4001u);
        foreach (var registration in escapeRegistrations)
        {
            Assert.True(service.TryHandleHotkeyMessage(GlobalHotkeyService.HotkeyMessage, new IntPtr(registration.Key)));
        }

        Assert.All(actionIds, actionId => Assert.Equal(ToolIds.ExitDrawingMode, actionId));

        service.SetEscapeHotkeyCaptureEnabled(false);

        Assert.DoesNotContain(native.ActiveRegistrations.Values, registration => registration.VirtualKey == 0x1B);
        Assert.All(escapeRegistrations, registration => Assert.Contains(registration.Key, native.UnregisteredIds));
    }

    [Fact]
    public void ApplyShortcuts_ReappliesScopedEscapeCaptureWhenDrawingIsAlreadyActive()
    {
        var native = new FakeHotkeyNativeMethods();
        var service = new GlobalHotkeyService(native);
        service.SetEscapeHotkeyCaptureEnabled(true);

        service.ApplyShortcuts(IntPtr.Zero, AppSettings.CreateDefaultShortcuts());

        Assert.Equal(2, native.ActiveRegistrations.Values.Count(registration => registration.VirtualKey == 0x1B));
    }

    [Fact]
    public void ApplyShortcuts_AllowsThreadMessageQueueTarget()
    {
        var native = new FakeHotkeyNativeMethods();
        var service = new GlobalHotkeyService(native);

        var result = service.ApplyShortcuts(IntPtr.Zero, new Dictionary<string, HotkeyGesture>
        {
            [ToolIds.Freehand] = HotkeyGesture.Parse("Alt+D"),
        });

        Assert.True(result.Succeeded);
        Assert.Equal(IntPtr.Zero, native.RegisteredWindowHandles.Single());
    }

    [Fact]
    public void TryHandleHotkeyMessage_RaisesActionEvent()
    {
        var native = new FakeHotkeyNativeMethods();
        var service = new GlobalHotkeyService(native);
        service.ApplyShortcuts(new IntPtr(123), new Dictionary<string, HotkeyGesture>
        {
            [ToolIds.Freehand] = HotkeyGesture.Parse("Alt+D"),
        });
        string? actionId = null;
        service.HotkeyPressed += (_, args) => actionId = args.ActionId;

        var handled = service.TryHandleHotkeyMessage(GlobalHotkeyService.HotkeyMessage, new IntPtr(native.RegisteredIds.Single()));

        Assert.True(handled);
        Assert.Equal(ToolIds.Freehand, actionId);
    }

    [Fact]
    public void TryMap_MapsLettersAndModifiers()
    {
        var mapped = HotkeyVirtualKeyMapper.TryMap(HotkeyGesture.Parse("Ctrl+Alt+D"), out var modifiers, out var virtualKey);

        Assert.True(mapped);
        Assert.Equal(0x0003u, modifiers);
        Assert.Equal((uint)'D', virtualKey);
    }

    private sealed class FakeHotkeyNativeMethods : IGlobalHotkeyNativeMethods
    {
        private int _registerCallCount;

        public int FailOnRegisterCall { get; init; } = -1;

        public List<int> RegisteredIds { get; } = [];

        public List<IntPtr> RegisteredWindowHandles { get; } = [];

        public List<int> UnregisteredIds { get; } = [];

        public Dictionary<int, (IntPtr WindowHandle, uint Modifiers, uint VirtualKey)> ActiveRegistrations { get; } = [];

        public bool RegisterHotKey(IntPtr windowHandle, int id, uint modifiers, uint virtualKey)
        {
            _registerCallCount++;
            if (_registerCallCount == FailOnRegisterCall)
            {
                return false;
            }

            RegisteredIds.Add(id);
            RegisteredWindowHandles.Add(windowHandle);
            ActiveRegistrations[id] = (windowHandle, modifiers, virtualKey);
            return true;
        }

        public bool UnregisterHotKey(IntPtr windowHandle, int id)
        {
            RegisteredIds.Remove(id);
            ActiveRegistrations.Remove(id);
            UnregisteredIds.Add(id);
            return true;
        }

        public int GetLastError()
        {
            return 1409;
        }
    }
}
