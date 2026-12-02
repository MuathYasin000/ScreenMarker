using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Threading;
using ScreenMarker.App.Native;
using WpfBrush = System.Windows.Media.Brush;

namespace ScreenMarker.App.Navigation;

public partial class ShortcutFeedback : Window
{
    private readonly DispatcherTimer _lifetime;
    private readonly TranslateTransform _lift = new();
    private int _version;

    public ShortcutFeedback()
    {
        InitializeComponent();
        Badge.RenderTransform = _lift;
        _lifetime = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(760) };
        _lifetime.Tick += OnLifetimeElapsed;
    }

    internal void Present(string label, string gesture, string? glyph, WpfBrush? color)
    {
        ++_version;
        _lifetime.Stop();
        ActionLabel.Text = label;
        GestureLabel.Text = gesture;
        AutomationProperties.SetName(this, label + ", " + gesture);
        Glyph.Data = glyph is null ? null : Geometry.Parse(glyph);
        Swatch.Fill = color;
        Swatch.Visibility = color is null ? Visibility.Collapsed : Visibility.Visible;

        var placement = NavigationPlacement.BesidePointer(System.Windows.Forms.Cursor.Position, 218, 70);
        Width = placement.Width;
        Height = placement.Height;
        WindowZOrderService.MoveWithoutActivation(this, placement.Bounds);
        if (SystemParameters.ClientAreaAnimation)
        {
            Badge.BeginAnimation(OpacityProperty, NavigationMotion.EaseTo(1, 155, IsVisible ? 0.75 : 0.15));
            _lift.BeginAnimation(TranslateTransform.YProperty, NavigationMotion.EaseTo(0, 190, 5));
        }
        else
        {
            Badge.BeginAnimation(OpacityProperty, null);
            _lift.BeginAnimation(TranslateTransform.YProperty, null);
        }

        if (!IsVisible)
        {
            Show();
        }

        WindowZOrderService.PlaceTopmostNoActivate(this);
        _lifetime.Start();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        WindowZOrderService.SetActivationEnabled(this, false);
        WindowZOrderService.SetPointerPassthrough(this, true);
    }

    protected override void OnClosed(EventArgs e)
    {
        ++_version;
        _lifetime.Stop();
        _lifetime.Tick -= OnLifetimeElapsed;
        base.OnClosed(e);
    }

    private void OnLifetimeElapsed(object? sender, EventArgs e)
    {
        _lifetime.Stop();
        if (!SystemParameters.ClientAreaAnimation)
        {
            Hide();
            return;
        }

        var version = _version;
        var fade = NavigationMotion.EaseTo(0, 170);
        fade.Completed += (_, _) =>
        {
            if (version == _version)
            {
                Hide();
            }
        };
        Badge.BeginAnimation(OpacityProperty, fade);
        _lift.BeginAnimation(TranslateTransform.YProperty, NavigationMotion.EaseTo(-4, 170));
    }
}