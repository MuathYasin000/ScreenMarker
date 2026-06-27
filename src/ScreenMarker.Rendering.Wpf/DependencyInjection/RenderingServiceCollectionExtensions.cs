using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.Rendering.Wpf.Diagnostics;

namespace ScreenMarker.Rendering.Wpf.DependencyInjection;

public static class RenderingServiceCollectionExtensions
{
    public static IServiceCollection AddScreenMarkerRendering(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton<IRenderingDiagnosticsProvider, WpfRenderingDiagnosticsProvider>();

        return services;
    }
}
