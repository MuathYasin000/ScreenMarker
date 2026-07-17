using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.Core.Application;
using ScreenMarker.Core.Settings;
using ScreenMarker.Core.Tools;
using ScreenMarker.Infrastructure.Diagnostics;
using ScreenMarker.Infrastructure.Hotkeys;
using ScreenMarker.Infrastructure.Profiles;
using ScreenMarker.Infrastructure.Settings;
using ScreenMarker.Infrastructure.Startup;
using ScreenMarker.Infrastructure.Storage;
using ScreenMarker.Infrastructure.Windows;

namespace ScreenMarker.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddScreenMarkerInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddSingleton(ScreenMarkerIdentity.Current);
        services.AddSingleton(ToolRegistry.CreateDefault());
        services.AddSingleton<IUserDataPathProvider, UserDataPathProvider>();
        services.AddSingleton<SettingsPathProvider>();
        services.AddSingleton<AppSettingsValidator>();
        services.AddSingleton<JsonSerializerOptions>(_ => SettingsJsonOptions.Create());
        services.AddSingleton<SettingsMigrationService>();
        services.AddSingleton<ISettingsStore, JsonSettingsStore>();
        services.AddSingleton<IDiagnosticsLogWriter, DiagnosticsLogWriter>();
        services.AddSingleton<ShortcutProfileService>();
        services.AddSingleton<IStartupRegistry, RegistryStartupRegistry>();
        services.AddSingleton<IStartupRegistrationService, StartupRegistrationService>();
        services.AddSingleton<IGlobalHotkeyNativeMethods, Win32GlobalHotkeyNativeMethods>();
        services.AddSingleton<IGlobalHotkeyService, GlobalHotkeyService>();
        services.AddSingleton<ILowLevelKeyboardHookNativeMethods, Win32LowLevelKeyboardHookNativeMethods>();
        services.AddSingleton<IEscapeKeyCaptureService, EscapeKeyCaptureService>();
        services.AddSingleton<IForegroundWindowNativeMethods, Win32ForegroundWindowNativeMethods>();
        services.AddSingleton<IForegroundWindowService, ForegroundWindowService>();

        return services;
    }
}
