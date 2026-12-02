using System.IO;
using System.Windows;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.App.Themes;
using ScreenMarker.Infrastructure.Settings;

namespace ScreenMarker.App.Startup;

public sealed class GettingStartedService(SettingsPathProvider paths, AppSettingsProvider settings)
{
    private string MarkerPath => Path.Combine(paths.SettingsDirectory, "getting-started-v1.completed");
    private GettingStartedWindow? _window;
    private bool _completedThisSession;

    public bool ShouldShow => !_completedThisSession && !File.Exists(MarkerPath);

    public void Show()
    {
        if (_window is not null)
        {
            _ = _window.Activate();
            return;
        }

        var appearance = settings.Current.Appearance.Mode;
        _ = NavigationAppearance.Apply(appearance, ThemePreferenceStore.ReadUseWindowsAccent());
        _window = new GettingStartedWindow(NavigationAppearance.IsDark(appearance), settings.Current.KeyboardShortcuts);
        if (System.Windows.Application.Current.MainWindow is { IsActive: true, IsVisible: true } owner)
        {
            _window.Owner = owner;
            _window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        _window.Closed += (_, _) =>
        {
            _window = null;
            _completedThisSession = true;
            try
            {
                Directory.CreateDirectory(paths.SettingsDirectory);
                using var marker = File.Open(MarkerPath, FileMode.OpenOrCreate, FileAccess.Write, FileShare.Read);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A read-only profile can still use the app for the rest of this session.
            }
        };
        _window.Show();
    }
}
