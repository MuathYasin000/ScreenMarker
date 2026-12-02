using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.App.Settings;
using ScreenMarker.App.Startup;
using ScreenMarker.App.Tray;
using ScreenMarker.App.ViewModels;
using ScreenMarker.Infrastructure.DependencyInjection;
using ScreenMarker.Rendering.Wpf.DependencyInjection;

namespace ScreenMarker.App.Composition;

internal static class ScreenMarkerHost
{
    public static ServiceProvider BuildServiceProvider(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();

        services.AddScreenMarkerInfrastructure();
        services.AddScreenMarkerRendering();
        services.AddSingleton<AppSettingsProvider>();
        services.AddSingleton<ApplicationLifecycleService>();
        services.AddSingleton<ISingleInstanceService, SingleInstanceService>();
        services.AddSingleton<TrayIconService>();
        services.AddSingleton<GettingStartedService>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddTransient<MainWindow>();
        configure?.Invoke(services);

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }
}
