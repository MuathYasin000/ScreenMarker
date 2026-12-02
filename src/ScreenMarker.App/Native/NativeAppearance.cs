using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Windows;
using SolidBrush = System.Windows.Media.SolidColorBrush;
using MediaColor = System.Windows.Media.Color;

namespace ScreenMarker.App.Native;

internal static class NativeAppearance
{
    private const int UseImmersiveDarkMode = 20;
    private const int WindowCornerPreference = 33;
    private const int CaptionColor = 35;
    private const int CaptionTextColor = 36;
    private const int DefaultColor = -1;
    private const int SystemBackdropType = 38;
    private const int DesktopAcrylic = 3;

    public static void ApplyFrame(nint handle, bool dark, bool popup)
    {
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            SetAttribute(handle, UseImmersiveDarkMode, dark ? 1 : 0);
            SetAttribute(handle, WindowCornerPreference, popup ? 3 : 2);
        }
    }

    public static bool TryEnableAcrylic(nint handle)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621))
        {
            return false;
        }

        var margins = new FrameMargins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        return DwmSetWindowAttribute(handle, SystemBackdropType, DesktopAcrylic, sizeof(int)) >= 0
            && DwmExtendFrameIntoClientArea(handle, in margins) >= 0;
    }

    public static void ApplyThemedCaption(Window window, nint handle)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            return;
        }

        void RefreshColors()
        {
            var caption = window.TryFindResource("GlassCaptionBrush") as SolidBrush;
            var text = window.TryFindResource("GlassTextBrush") as SolidBrush;
            SetAttribute(handle, CaptionColor, SystemParameters.HighContrast || caption is null ? DefaultColor : ColorRef(caption.Color));
            SetAttribute(handle, CaptionTextColor, SystemParameters.HighContrast || text is null ? DefaultColor : ColorRef(text.Color));
        }

        PropertyChangedEventHandler onSystemChange = (_, args) =>
        {
            if (args.PropertyName == nameof(SystemParameters.HighContrast))
            {
                _ = window.Dispatcher.InvokeAsync(() =>
                {
                    if (window.IsLoaded)
                    {
                        RefreshColors();
                    }
                }, System.Windows.Threading.DispatcherPriority.ContextIdle);
            }
        };
        SystemParameters.StaticPropertyChanged += onSystemChange;
        window.Closed += (_, _) => SystemParameters.StaticPropertyChanged -= onSystemChange;
        RefreshColors();
    }

    private static int ColorRef(MediaColor color) => color.R | color.G << 8 | color.B << 16;

    private static void SetAttribute(nint handle, int attribute, int value) =>
        _ = DwmSetWindowAttribute(handle, attribute, value, sizeof(int));

    [StructLayout(LayoutKind.Sequential)]
    private struct FrameMargins
    {
        public int Left, Right, Top, Bottom;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint handle, int attribute, in int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(nint handle, in FrameMargins margins);
}
