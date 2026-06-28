using System.Windows;
using WpfApplication = System.Windows.Application;

namespace ScreenMarker.App.Lifecycle;

public sealed class ApplicationLifecycleService
{
    private MainWindow? _mainWindow;

    public bool IsShutdownRequested { get; private set; }

    public bool IsTrayAvailable { get; private set; }

    public void AttachMainWindow(MainWindow mainWindow)
    {
        _mainWindow = mainWindow ?? throw new ArgumentNullException(nameof(mainWindow));
    }

    public void SetTrayAvailable(bool isAvailable)
    {
        IsTrayAvailable = isAvailable;
    }

    public void RestoreMainWindow()
    {
        RestoreMainWindow(openSettingsPanel: false);
    }

    public void ShowSettingsPanel()
    {
        RestoreMainWindow(openSettingsPanel: true);
    }

    private void RestoreMainWindow(bool openSettingsPanel)
    {
        if (_mainWindow is null)
        {
            return;
        }

        if (!_mainWindow.IsVisible)
        {
            _mainWindow.Show();
        }

        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }

        _mainWindow.Activate();

        if (openSettingsPanel)
        {
            _mainWindow.OpenSettingsPanel();
        }
    }

    public void RequestShutdown(int exitCode = 0)
    {
        IsShutdownRequested = true;
        WpfApplication.Current.Shutdown(exitCode);
    }
}
