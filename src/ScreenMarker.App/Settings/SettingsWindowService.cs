using System.Windows;
using System.Windows.Interop;
using Microsoft.Extensions.DependencyInjection;
using WpfApplication = System.Windows.Application;

namespace ScreenMarker.App.Settings;

public sealed class SettingsWindowService
{
    private readonly IServiceProvider _serviceProvider;
    private SettingsWindow? _window;

    public SettingsWindowService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    public void Show(Window? owner = null)
    {
        if (_window is not null)
        {
            if (!_window.IsVisible)
            {
                _window.Show();
            }

            _window.Activate();
            return;
        }

        _window = _serviceProvider.GetRequiredService<SettingsWindow>();
        var resolvedOwner = owner ?? WpfApplication.Current.MainWindow;
        if (resolvedOwner is not null && resolvedOwner != _window)
        {
            _window.Owner = resolvedOwner;
            _window.ViewModel.SetHotkeyWindowHandle(new WindowInteropHelper(resolvedOwner).EnsureHandle());
        }

        _window.Closed += (_, _) => _window = null;
        _window.Show();
        _window.Activate();
    }
}
