using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.Rendering.Wpf.Diagnostics;
using ScreenMarker.Rendering.Wpf.Monitors;
using ScreenMarker.Rendering.Wpf.Native;
using ScreenMarker.Rendering.Wpf.Overlay;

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

        return services;
    }
}
