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

    public static OverlayWindowStyles AddInteractiveOverlayStyles(OverlayWindowStyles current)
    {
        return current & ~(OverlayWindowStyles.Transparent | OverlayWindowStyles.NoActivate);
    }
}
