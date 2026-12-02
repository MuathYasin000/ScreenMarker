using Microsoft.Win32;
using System.Windows;
using System.Windows.Media;
using ScreenMarker.Core.Settings;
using MediaColor = System.Windows.Media.Color;
using WpfBrushes = System.Windows.Media.Brushes;
using WpfSystemColors = System.Windows.SystemColors;

namespace ScreenMarker.App.Themes;

internal static class NavigationAppearance
{
    private static readonly string[] ArtworkBrushes =
    [
        "GuideArtworkBrush", "GuideArtworkGlowBrush", "GuideArtworkLineBrush", "GuideArtworkDotBrush", "GuideArtworkTextBrush",
        "GuideArtworkCardBrush", "GuideArtworkRimBrush", "GuideArtworkGridBrush",
    ];

    public static bool IsDark(AppearanceMode mode)
    {
        if (mode != AppearanceMode.System)
        {
            return mode == AppearanceMode.Dark;
        }

        using var settings = OpenAppearanceSettings();
        return settings?.GetValue("AppsUseLightTheme") is 0;
    }

    private static RegistryKey? OpenAppearanceSettings() =>
        Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");

    public static bool Apply(AppearanceMode mode, bool useWindowsAccent)
    {
        var resources = System.Windows.Application.Current.Resources;
        using var settings = OpenAppearanceSettings();
        var highContrast = SystemParameters.HighContrast;
        var dark = mode == AppearanceMode.Dark
            || mode == AppearanceMode.System && settings?.GetValue("AppsUseLightTheme") is 0;
        var transparent = !highContrast && settings?.GetValue("EnableTransparency") is not 0
            && OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621)
            && !System.Windows.Forms.SystemInformation.TerminalServerSession;
        if (highContrast)
        {
            resources["GlassTextBrush"] = WpfSystemColors.WindowTextBrush;
            resources["GlassPanelBrush"] = WpfSystemColors.WindowBrush;
            resources["GlassMutedTextBrush"] = WpfSystemColors.WindowTextBrush;
            resources["GlassSectionBrush"] = WpfSystemColors.WindowBrush;
            resources["GlassControlBrush"] = WpfSystemColors.ControlBrush;
            resources["GlassControlBorderBrush"] = WpfSystemColors.WindowTextBrush;
            resources["GlassPrimaryBrush"] = WpfSystemColors.HighlightBrush;
            resources["GlassPrimaryTextBrush"] = WpfSystemColors.HighlightTextBrush;
            resources["GlassPrimaryHoverBrush"] = WpfSystemColors.HighlightBrush;
            resources["GlassPrimaryPressedBrush"] = WpfSystemColors.HighlightBrush;
            resources["GlassSliceBrush"] = WpfSystemColors.WindowBrush;
            resources["GlassHoverBrush"] = WpfSystemColors.ControlBrush;
            resources["GlassSelectedBrush"] = WpfSystemColors.HighlightBrush;
            resources["GlassAccentBrush"] = WpfSystemColors.HighlightBrush;
            resources["GlassSelectedTextBrush"] = WpfSystemColors.HighlightTextBrush;
            resources["GlassNeutralBrush"] = WpfSystemColors.ControlBrush;
            resources["GlassRaisedBrush"] = WpfSystemColors.ControlBrush;
            resources["GlassButtonEdgeBrush"] = WpfSystemColors.WindowTextBrush;
            resources["GlassDividerBrush"] = WpfSystemColors.WindowTextBrush;
            resources["GlassFocusBrush"] = WpfSystemColors.WindowTextBrush;
            resources["GlassEdgeBrush"] = WpfSystemColors.WindowTextBrush;
            resources["GlassSpecularBrush"] = WpfBrushes.Transparent;
            resources["GuideArtworkBrush"] = WpfSystemColors.WindowBrush;
            resources["GuideArtworkGlowBrush"] = WpfBrushes.Transparent;
            resources["GuideArtworkLineBrush"] = WpfSystemColors.WindowTextBrush;
            resources["GuideArtworkDotBrush"] = WpfSystemColors.HighlightBrush;
            resources["GuideArtworkTextBrush"] = WpfSystemColors.WindowTextBrush;
            resources["GuideArtworkCardBrush"] = WpfSystemColors.WindowBrush;
            resources["GuideArtworkRimBrush"] = WpfSystemColors.WindowTextBrush;
            resources["GuideArtworkGridBrush"] = WpfBrushes.Transparent;
            return false;
        }

        var text = dark ? MediaColor.FromRgb(245, 241, 251) : MediaColor.FromRgb(35, 29, 49);
        var panel = dark ? MediaColor.FromRgb(29, 25, 44) : MediaColor.FromRgb(249, 247, 252);
        SetColor(resources, "GlassTextBrush", text);
        SetColor(resources, "GlassPanelBrush", panel);
        SetColor(resources, "GlassCaptionBrush", dark ? 0xFF272237 : 0xFFF0EDF5);
        SetColor(resources, "GlassMutedTextBrush", dark ? 0xFFC0B8D0 : 0xFF5B536B);
        SetColor(resources, "GlassSectionBrush", dark ? 0xFF252036 : 0xFFF1EEF6);
        SetColor(resources, "GlassControlBrush", dark ? 0xFF302A43 : 0xFFFFFFFF);
        SetColor(resources, "GlassControlBorderBrush", dark ? 0xFF817891 : 0xFF8D849F);
        SetColor(resources, "GlassDividerBrush", dark ? 0xFF494159 : 0xFFD9D3E2);
        SetColor(resources, "GlassButtonEdgeBrush", dark ? 0xFF494059 : 0xFFD9D3E5);
        SetColor(resources, "GlassRaisedBrush", dark ? 0xFF352D49 : 0xFFFFFFFF);
        SetColor(resources, "GlassSliceBrush", (dark, transparent) switch
        {
            (true, true) => 0xE0241D35,
            (true, false) => 0xFF241E36,
            (false, true) => 0xCAF6F3FA,
            _ => 0xFFF1EDF7,
        });
        SetColor(resources, "GlassHoverBrush", dark ? 0xFF403550 : 0xFFFDFBFF);
        var accent = useWindowsAccent ? SystemParameters.WindowGlassColor
            : MediaColor.FromRgb(249, 183, 123);
        accent.A = 255;
        var accentInk = useWindowsAccent ? accent
            : dark ? MediaColor.FromRgb(255, 202, 151) : MediaColor.FromRgb(128, 63, 32);
        var selected = Mix(panel, accent, dark ? 0.21 : 0.39);
        SetColor(resources, "GlassAccentBrush", WithContrast(accentInk, panel, text, 5));
        SetColor(resources, "GlassFocusBrush", WithContrast(accentInk, panel, text, 5));
        SetColor(resources, "GlassSelectedTextBrush", WithContrast(accentInk, selected, text, 5));
        SetColor(resources, "GlassSelectedBrush", selected);
        var primaryText = RelativeLuminance(accent) >= 0.179 ? Colors.Black : Colors.White;
        var primaryShade = primaryText == Colors.Black ? Colors.White : Colors.Black;
        SetColor(resources, "GlassPrimaryBrush", WithContrast(accent, primaryText, primaryShade, 5));
        SetColor(resources, "GlassPrimaryTextBrush", primaryText);
        SetColor(resources, "GlassPrimaryHoverBrush", WithContrast(Mix(accent, primaryShade, 0.19), primaryText, primaryShade, 5));
        SetColor(resources, "GlassPrimaryPressedBrush", WithContrast(Mix(accent, primaryShade, 0.08), primaryText, primaryShade, 5));
        SetColor(resources, "GlassNeutralBrush", dark ? 0xFF2C263D : 0xFFEAE5F0);
        SetBrush(resources, "GlassEdgeBrush", dark ? "GlassDarkEdgeBrush" : "GlassLightEdgeBrush");
        SetBrush(resources, "GlassSpecularBrush", dark ? "GlassDarkSpecularBrush" : "GlassLightSpecularBrush");
        foreach (var key in ArtworkBrushes)
        {
            resources.Remove(key);
        }

        return transparent;
    }

    private static void SetBrush(ResourceDictionary resources, string key, string source)
    {
        var brush = resources[source];
        if (!ReferenceEquals(resources[key], brush))
        {
            resources[key] = brush;
        }
    }

    private static MediaColor WithContrast(MediaColor foreground, MediaColor background, MediaColor towards, double minimum)
    {
        var backgroundLuminance = RelativeLuminance(background);
        for (var step = 0; step < 20; step++)
        {
            var candidate = Mix(foreground, towards, step / 20.0);
            var luminance = RelativeLuminance(candidate);
            if ((Math.Max(luminance, backgroundLuminance) + 0.05) / (Math.Min(luminance, backgroundLuminance) + 0.05) >= minimum)
            {
                return candidate;
            }
        }

        return towards;
    }

    private static void SetColor(ResourceDictionary resources, string key, uint argb)
    {
        SetColor(resources, key, MediaColor.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));
    }

    private static void SetColor(ResourceDictionary resources, string key, MediaColor value)
    {
        if (resources[key] is SolidColorBrush current && current.Color == value)
        {
            return;
        }

        var brush = new SolidColorBrush(value);
        brush.Freeze();
        resources[key] = brush;
    }

    private static MediaColor Mix(MediaColor background, MediaColor foreground, double opacity)
    {
        byte Channel(byte under, byte over) => (byte)Math.Round(under + (over - under) * opacity);
        return MediaColor.FromRgb(Channel(background.R, foreground.R), Channel(background.G, foreground.G),
            Channel(background.B, foreground.B));
    }

    private static double RelativeLuminance(MediaColor color)
    {
        static double Linear(byte channel)
        {
            var component = channel / 255.0;
            return component <= 0.04045 ? component / 12.92 : Math.Pow((component + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
    }
}
