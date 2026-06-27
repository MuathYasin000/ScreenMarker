namespace ScreenMarker.Rendering.Wpf.Native;

[Flags]
public enum OverlayWindowStyles
{
    None = 0,
    Transparent = 0x00000020,
    Layered = 0x00080000,
    ToolWindow = 0x00000080,
    NoActivate = 0x08000000,
}
