namespace ScreenMarker.Rendering.Wpf.Native;

public static class OverlayWindowStyleCalculator
{
    public static OverlayWindowStyles AddIdleOverlayStyles(OverlayWindowStyles current)
    {
        return current |
               OverlayWindowStyles.Transparent |
               OverlayWindowStyles.Layered |
               OverlayWindowStyles.ToolWindow |
               OverlayWindowStyles.NoActivate;
    }

    public static OverlayWindowStyles RemoveClickThrough(OverlayWindowStyles current)
    {
        return current & ~OverlayWindowStyles.Transparent;
    }
}
