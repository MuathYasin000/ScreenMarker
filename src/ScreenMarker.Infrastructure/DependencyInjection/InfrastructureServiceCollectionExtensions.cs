using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.Core.Application;
using ScreenMarker.Infrastructure.Storage;

namespace ScreenMarker.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddScreenMarkerInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton(ScreenMarkerIdentity.Current);
        services.AddSingleton<IUserDataPathProvider, UserDataPathProvider>();

        return services;
    }
}
