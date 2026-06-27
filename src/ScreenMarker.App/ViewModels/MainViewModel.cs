using ScreenMarker.Core.Application;
using ScreenMarker.Infrastructure.Storage;
using ScreenMarker.Rendering.Wpf.Diagnostics;

namespace ScreenMarker.App.ViewModels;

public sealed class MainViewModel
{
    public MainViewModel(
        ScreenMarkerIdentity screenMarkerIdentity,
        IUserDataPathProvider userDataPathProvider,
        IRenderingDiagnosticsProvider renderingDiagnosticsProvider)
    {
        ArgumentNullException.ThrowIfNull(screenMarkerIdentity);
        ArgumentNullException.ThrowIfNull(userDataPathProvider);
        ArgumentNullException.ThrowIfNull(renderingDiagnosticsProvider);

        var renderingDiagnostics = renderingDiagnosticsProvider.Capture();

        ProductName = screenMarkerIdentity.ProductName;
        VersionText = $"Version {screenMarkerIdentity.DisplayVersion}";
        StatusText = "Ready.";
        RenderingTierText = $"WPF rendering tier {renderingDiagnostics.Tier}";
        UserDataDirectory = userDataPathProvider.GetApplicationDataDirectory(screenMarkerIdentity);
    }

    public string ProductName { get; }

    public string VersionText { get; }

    public string StatusText { get; }

    public string RenderingTierText { get; }

    public string UserDataDirectory { get; }
}
