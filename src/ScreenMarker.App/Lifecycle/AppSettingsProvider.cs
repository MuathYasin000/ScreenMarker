using ScreenMarker.Core.Settings;

namespace ScreenMarker.App.Lifecycle;

public sealed class AppSettingsProvider
{
    public AppSettings Current { get; private set; } = AppSettings.CreateDefault();

    public void Update(AppSettings settings)
    {
        Current = settings ?? throw new ArgumentNullException(nameof(settings));
    }
}
