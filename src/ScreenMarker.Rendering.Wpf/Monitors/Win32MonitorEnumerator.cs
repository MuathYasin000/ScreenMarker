using System.Runtime.InteropServices;
using ScreenMarker.Core.Drawing;

namespace ScreenMarker.Rendering.Wpf.Monitors;

public sealed class Win32MonitorEnumerator : IMonitorEnumerator
{
    private const int MonitorInfoPrimary = 0x00000001;

    public IReadOnlyList<DisplayMonitor> GetMonitors()
    {
        var monitors = new List<DisplayMonitor>();

        if (!NativeMethods.EnumDisplayMonitors(
            IntPtr.Zero,
            IntPtr.Zero,
            (monitorHandle, _, _, _) =>
            {
                monitors.Add(CreateMonitor(monitorHandle));
                return true;
            },
            IntPtr.Zero))
        {
            throw new InvalidOperationException("EnumDisplayMonitors failed.");
        }

        return monitors;
    }

    private static DisplayMonitor CreateMonitor(IntPtr monitorHandle)
    {
        var info = new NativeMethods.MonitorInfoEx();
        info.Size = Marshal.SizeOf<NativeMethods.MonitorInfoEx>();

        if (!NativeMethods.GetMonitorInfo(monitorHandle, ref info))
        {
            throw new InvalidOperationException("GetMonitorInfo failed.");
        }

        var (dpiX, dpiY) = TryGetDpi(monitorHandle);

        return new DisplayMonitor(
            DeviceName: info.DeviceName,
            BoundsPixels: ToCanvasRect(info.Monitor),
            WorkAreaPixels: ToCanvasRect(info.WorkArea),
            DpiScaleX: dpiX / 96.0,
            DpiScaleY: dpiY / 96.0,
            IsPrimary: (info.Flags & MonitorInfoPrimary) == MonitorInfoPrimary);
    }

    private static (uint DpiX, uint DpiY) TryGetDpi(IntPtr monitorHandle)
    {
        try
        {
            var result = NativeMethods.GetDpiForMonitor(monitorHandle, NativeMethods.MonitorDpiType.EffectiveDpi, out var dpiX, out var dpiY);
            return result == 0 ? (dpiX, dpiY) : (96, 96);
        }
        catch (DllNotFoundException)
        {
            return (96, 96);
        }
        catch (EntryPointNotFoundException)
        {
            return (96, 96);
        }
    }

    private static CanvasRect ToCanvasRect(NativeMethods.Rect rect)
    {
        return new CanvasRect(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
    }

    private static partial class NativeMethods
    {
        public delegate bool MonitorEnumProc(IntPtr monitorHandle, IntPtr deviceContext, IntPtr rectangle, IntPtr data);

        public enum MonitorDpiType
        {
            EffectiveDpi = 0,
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct MonitorInfoEx
        {
            public int Size;
            public Rect Monitor;
            public Rect WorkArea;
            public int Flags;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceName;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetMonitorInfo(IntPtr monitorHandle, ref MonitorInfoEx monitorInfo);

        [DllImport("shcore.dll")]
        public static extern int GetDpiForMonitor(IntPtr monitorHandle, MonitorDpiType dpiType, out uint dpiX, out uint dpiY);
    }
}
