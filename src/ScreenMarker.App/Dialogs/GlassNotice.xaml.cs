using System.Windows;
using System.Windows.Interop;
using System.Windows.Markup;
using ScreenMarker.App.Native;
using ScreenMarker.App.Themes;
using ScreenMarker.App.ViewModels;
using ScreenMarker.Core.Settings;
using WpfApplication = System.Windows.Application;
using WpfMessageBox = System.Windows.MessageBox;

namespace ScreenMarker.App.Dialogs;

public partial class GlassNotice : Window
{
    private GlassNotice(string title, string text, MessageBoxImage icon)
    {
        InitializeComponent();
        Title = title;
        NoticeText.Text = text;
        NoticeGlyph.Text = icon switch
        {
            MessageBoxImage.Error => "\uEA39",
            MessageBoxImage.Warning => "\uE7BA",
            _ => "\uE946",
        };
    }

    public static void ShowMessage(string title, string text, MessageBoxImage fallbackIcon)
    {
        try
        {
            var notice = new GlassNotice(title, text, fallbackIcon);
            if (WpfApplication.Current.MainWindow is Window { IsVisible: true } owner)
            {
                notice.Owner = owner;
                notice.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }

            _ = notice.ShowDialog();
        }
        catch (Exception exception) when (exception is XamlParseException or InvalidOperationException)
        {
            WpfMessageBox.Show(text, title, MessageBoxButton.OK, fallbackIcon);
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var settings = (WpfApplication.Current.MainWindow?.DataContext as MainViewModel)?.Settings;
        var useGlass = NavigationAppearance.Apply(settings?.AppearanceMode ?? AppearanceMode.System,
            settings?.UseWindowsAccent ?? ThemePreferenceStore.ReadUseWindowsAccent());
        var hwnd = new WindowInteropHelper(this).Handle;
        var source = HwndSource.FromHwnd(hwnd);
        var dark = TryFindResource("GlassPanelBrush") is System.Windows.Media.SolidColorBrush fill
            && fill.Color.R < 128;
        NativeAppearance.ApplyFrame(hwnd, dark, popup: false);
        NativeAppearance.ApplyThemedCaption(this, hwnd);
        if (useGlass && NativeAppearance.TryEnableAcrylic(hwnd) && source?.CompositionTarget is { } composition)
        {
            composition.BackgroundColor = System.Windows.Media.Colors.Transparent;
            Background = System.Windows.Media.Brushes.Transparent;
        }
    }
}
