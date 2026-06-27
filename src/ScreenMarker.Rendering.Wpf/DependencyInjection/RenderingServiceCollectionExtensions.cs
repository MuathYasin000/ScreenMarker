using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.Rendering.Wpf.Diagnostics;
using ScreenMarker.Rendering.Wpf.Input;
using ScreenMarker.Rendering.Wpf.Monitors;
using ScreenMarker.Rendering.Wpf.Native;
using ScreenMarker.Rendering.Wpf.Notebook;
using ScreenMarker.Rendering.Wpf.Overlay;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Wpf.DependencyInjection;

public static class RenderingServiceCollectionExtensions
{
    public static IServiceCollection AddScreenMarkerRendering(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IRenderingDiagnosticsProvider, WpfRenderingDiagnosticsProvider>();
        services.AddSingleton<IMonitorEnumerator, Win32MonitorEnumerator>();
        services.AddSingleton<IOverlayWindowNativeService, Win32OverlayWindowNativeService>();
        services.AddSingleton<IOverlayCoordinator, OverlayCoordinator>();
        services.AddSingleton<DefaultRuledNotebookTheme>();
        services.AddSingleton<INotebookTheme>(serviceProvider => serviceProvider.GetRequiredService<DefaultRuledNotebookTheme>());
        services.AddSingleton<NotebookThemeRegistry>();
        services.AddSingleton<WpfDrawingElementRenderer>();
        services.AddSingleton<IOverlayDrawingController, OverlayDrawingController>();

        return services;
    }
}
