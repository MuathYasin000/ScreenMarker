using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using ScreenMarker.App.Native;
using ScreenMarker.App.Navigation;
using ScreenMarker.Core.Application;
using ScreenMarker.Core.Hotkeys;
using ScreenMarker.Core.Tools;

namespace ScreenMarker.App.Startup;

internal partial class GettingStartedWindow : Window
{
    private const int LastPage = 2;
    private readonly bool _isDark;
    private readonly string _penHint;
    private int _page;

    internal GettingStartedWindow(bool isDark, IReadOnlyDictionary<string, HotkeyGesture> shortcuts)
    {
        InitializeComponent();
        Title = $"Getting started with {ScreenMarkerIdentity.DisplayName}";
        _isDark = isDark;
        _penHint = shortcuts.TryGetValue(ToolIds.Freehand, out var pen) && pen.IsGlobal
            ? $"{pen} for Pen  ·  Esc to exit drawing"
            : "Choose Pen in the wheel  ·  Esc to exit drawing";
        PracticeCanvas.DefaultDrawingAttributes.Color = TryFindResource("GlassAccentBrush") is System.Windows.Media.SolidColorBrush ink
            ? ink.Color
            : System.Windows.SystemColors.WindowTextColor;
        PracticeCanvas.DefaultDrawingAttributes.Width = 4;
        PracticeCanvas.DefaultDrawingAttributes.Height = 4;
        ShowPage(0);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        MaxWidth = Math.Max(MinWidth, SystemParameters.WorkArea.Width);
        MaxHeight = Math.Max(MinHeight, SystemParameters.WorkArea.Height);
        var handle = new WindowInteropHelper(this).Handle;
        NativeAppearance.ApplyFrame(handle, _isDark, popup: false);
        NativeAppearance.ApplyThemedCaption(this, handle);
    }

    private void OnNext(object sender, RoutedEventArgs e)
    {
        if (_page == LastPage)
        {
            Close();
            return;
        }

        ShowPage(_page + 1);
    }

    private void OnBack(object sender, RoutedEventArgs e) => ShowPage(_page - 1);

    private void OnSkip(object sender, RoutedEventArgs e) => Close();

    private void OnClear(object sender, RoutedEventArgs e) => PracticeCanvas.Strokes.Clear();

    private void OnGuideSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var compact = e.NewSize.Width < 610;
        ArtworkColumn.Width = compact ? new GridLength(0) : new GridLength(5, GridUnitType.Star);
        ArtworkPane.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
        GuideContent.Margin = compact ? new Thickness(9, 7, 9, 5) : new Thickness(32, 7, 9, 5);
    }

    private void OnArtworkSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var border = (System.Windows.Controls.Border)sender;
        var clip = new RectangleGeometry(new Rect(e.NewSize), border.CornerRadius.TopLeft, border.CornerRadius.TopLeft);
        clip.Freeze();
        border.Clip = clip;
    }

    private void ShowPage(int page)
    {
        _page = page;
        StepLabel.Text = $"{page + 1} of {LastPage + 1}";
        for (var index = 0; index < ProgressMarkers.Children.Count; index++)
        {
            var marker = (System.Windows.Controls.Border)ProgressMarkers.Children[index];
            marker.SetResourceReference(System.Windows.Controls.Border.BackgroundProperty,
                index == page ? "GlassAccentBrush" : "GlassDividerBrush");
        }

        (Heading.Text, Description.Text, Keys.Text) = page switch
        {
            0 => ("Mark up your screen",
                $"Draw over a window, point out a detail, or open a notebook. When {ScreenMarkerIdentity.DisplayName} is tucked away, find it in the Windows notification area.",
                "Hold Left Alt to open the tool wheel"),
            1 => ("Pick a tool and draw",
                "Hold Left Alt, then click a tool anywhere in its slice. Drag on the screen to draw. Open the gear in the middle of the wheel to change shortcuts and appearance.",
                _penHint),
            _ => ("Try a stroke",
                "Draw in the practice area below. On the desktop, press Esc when you’re done to return control to your previous app.",
                "1–9 for colors while drawing  ·  Scroll to change width"),
        };
        Practice.Visibility = page == LastPage ? Visibility.Visible : Visibility.Collapsed;
        BackButton.Visibility = page > 0 ? Visibility.Visible : Visibility.Collapsed;
        SkipButton.Visibility = page < LastPage ? Visibility.Visible : Visibility.Collapsed;
        NextButton.Content = page == LastPage ? "Done" : "Next";
        var animate = IsLoaded && SystemParameters.ClientAreaAnimation;
        PageContent.BeginAnimation(OpacityProperty, animate ? NavigationMotion.EaseTo(1, 155, 0.50) : null);
        PageContent.RenderTransform.BeginAnimation(TranslateTransform.YProperty,
            animate ? NavigationMotion.EaseTo(0, 175, 5) : null);
        _ = NextButton.Focus();
    }
}
