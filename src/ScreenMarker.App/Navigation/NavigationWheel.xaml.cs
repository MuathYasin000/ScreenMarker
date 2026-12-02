using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using ScreenMarker.App.ViewModels;
using ScreenMarker.Core.Tools;
using ScreenMarker.Rendering.Wpf.Input;
using WpfButton = System.Windows.Controls.Button;
using WpfPoint = System.Windows.Point;
using WpfSize = System.Windows.Size;
using WpfPath = System.Windows.Shapes.Path;
using WpfBinding = System.Windows.Data.Binding;

namespace ScreenMarker.App.Navigation;

public partial class NavigationWheel : System.Windows.Controls.UserControl
{
    public const int Diameter = 368;
    private static readonly WpfPoint Center = new(184, 169);
    private const double OuterRadius = 151;
    private const double InnerRadius = 69;
    internal const double StartAngle = 157.5;
    internal const double SweepAngle = 225;
    private readonly List<(WheelSegment Button, OverlayToolMode? Tool)> _buttons = [];

    public NavigationWheel()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    public event EventHandler? ToolInvoked;

    public void SetBackdrop(BitmapSource? image) => Backdrop.Source = image;

    public void SelectTool(OverlayToolMode tool, bool isNotebook)
    {
        foreach (var (button, mode) in _buttons)
        {
            button.IsSelected = mode is { } current ? current == tool : isNotebook;
        }
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        Segments.Children.Clear();
        _buttons.Clear();
        if (e.NewValue is not MainViewModel model)
        {
            return;
        }

        var tools = new (string ActionId, ICommand Command, OverlayToolMode? Mode)[]
        {
            (ToolIds.Freehand, model.PenCommand, OverlayToolMode.Freehand),
            (ToolIds.Eraser, model.EraserCommand, OverlayToolMode.Eraser),
            (ToolIds.Line, model.LineCommand, OverlayToolMode.Line),
            (ToolIds.Arrow, model.ArrowCommand, OverlayToolMode.Arrow),
            (ToolIds.Rectangle, model.RectangleCommand, OverlayToolMode.Rectangle),
            (ToolIds.Notebook, model.NotebookCommand, null),
        };

        var aperture = new GeometryGroup { FillRule = FillRule.Nonzero };
        var sweep = SweepAngle / tools.Length;
        for (var index = 0; index < tools.Length; index++)
        {
            var (actionId, command, mode) = tools[index];
            var glyph = NavigationGlyph.ForAction(actionId)!;
            var start = StartAngle + index * sweep;
            var end = start + sweep;
            var angle = (start + end) / 2;
            var shape = CreateSegment(start + 1.1, end - 1.1, InnerRadius, OuterRadius);
            var hitArea = CreateHitArea(start, end);
            aperture.Children.Add(shape);

            var button = new WheelSegment
            {
                Shape = shape,
                HitArea = hitArea,
                Style = (Style)FindResource("WheelSegmentButton"),
                Command = command,
                ToolTip = glyph.Label,
            };
            AutomationProperties.SetName(button, glyph.Label);
            var midpoint = Polar(116, angle);
            button.ArtworkOrigin = new WpfPoint(midpoint.X / Diameter, midpoint.Y / Diameter);
            var inward = Polar(-21, angle);
            button.EntranceOffset = inward - Center;
            button.Content = CreateLabel(button, glyph.Label, glyph.Path, midpoint);
            button.Click += (_, _) => ToolInvoked?.Invoke(this, EventArgs.Empty);
            Segments.Children.Add(button);
            _buttons.Add((button, mode));
        }

        aperture.Children.Add(new EllipseGeometry(new Rect(153, 139, 62, 62)));
        aperture.Children.Add(new RectangleGeometry(new Rect(77, 233, 214, 65), 24, 24));
        aperture.Children.Add(new RectangleGeometry(new Rect(99, 307, 170, 48), 24, 24));
        aperture.Freeze();
        Backdrop.Clip = aperture;
    }

    internal void PlayEntrance() => SetEntrance(SystemParameters.ClientAreaAnimation);

    internal void StopEntrance() => SetEntrance(animate: false);

    private void SetEntrance(bool animate)
    {
        for (var index = 0; index < _buttons.Count; index++)
        {
            _buttons[index].Button.Reveal(animate, 20 + index * 14, 2.5 - index);
        }

        var hubScale = (ScaleTransform)SettingsGlyph.RenderTransform;
        hubScale.BeginAnimation(ScaleTransform.ScaleXProperty, animate ? NavigationMotion.Settle(0.76, 1, 1.05, 210, 0) : null);
        hubScale.BeginAnimation(ScaleTransform.ScaleYProperty, animate ? NavigationMotion.Settle(0.76, 1, 1.05, 210, 0) : null);
        Backdrop.BeginAnimation(OpacityProperty, animate ? NavigationMotion.Reveal(0, 0.72, 190, 50) : null);
        RevealShelf(PaletteShelf, animate, 10, 50);
        RevealShelf(ActionShelf, animate, 13, 72);
    }

    private static void RevealShelf(FrameworkElement element, bool animate, double offset, int delay)
    {
        var lift = (TranslateTransform)element.RenderTransform;
        lift.BeginAnimation(TranslateTransform.YProperty, animate ? NavigationMotion.Settle(-offset, 0, 1, 205, delay) : null);
        element.BeginAnimation(OpacityProperty, animate ? NavigationMotion.Reveal(0.24, 1, 165, delay) : null);
    }

    private static Geometry CreateHitArea(double start, double end)
    {
        const double inner = 30;
        const double outer = OuterRadius + 3;
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(Polar(outer, start), isFilled: true, isClosed: true);
            path.ArcTo(Polar(outer, end), new WpfSize(outer, outer), 0, false, SweepDirection.Clockwise, false, false);
            path.LineTo(Polar(inner, end), false, false);
            path.ArcTo(Polar(inner, start), new WpfSize(inner, inner), 0, false, SweepDirection.Counterclockwise, false, false);
        }

        geometry.Freeze();
        return geometry;
    }

    private void OnUtilityLoaded(object sender, RoutedEventArgs e)
    {
        var button = (WpfButton)sender;
        button.Loaded -= OnUtilityLoaded;
        button.ApplyTemplate();
        if (VisualTreeHelper.GetChildrenCount(button) == 0 || VisualTreeHelper.GetChild(button, 0) is not FrameworkElement artwork)
        {
            return;
        }

        var lift = new TranslateTransform();
        artwork.RenderTransform = lift;
        button.MouseEnter += (_, _) => Move(-1.5);
        button.MouseLeave += (_, _) => Move(0);
        button.PreviewMouseLeftButtonDown += (_, _) => Move(1);
        button.PreviewMouseLeftButtonUp += (_, _) => Move(button.IsMouseOver ? -1.5 : 0);

        void Move(double value)
        {
            lift.BeginAnimation(TranslateTransform.YProperty, SystemParameters.ClientAreaAnimation
                ? NavigationMotion.EaseTo(value, 115)
                : null);
        }
    }

    private static FrameworkElement CreateLabel(WpfButton button, string name, string icon, WpfPoint point)
    {
        var canvas = new Canvas();
        var symbol = new WpfPath
        {
            Data = Geometry.Parse(icon),
            Width = 21,
            Height = 21,
            Stretch = Stretch.Uniform,
            StrokeThickness = 1.65,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
        };
        symbol.SetBinding(WpfPath.StrokeProperty, new WpfBinding(nameof(WpfButton.Foreground)) { Source = button });
        var label = new TextBlock
        {
            Text = name,
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            Margin = new Thickness(0, 3, 0, 0),
        };
        label.SetBinding(TextBlock.ForegroundProperty, new WpfBinding(nameof(WpfButton.Foreground)) { Source = button });
        var stack = new StackPanel { Width = 58 };
        stack.Children.Add(symbol);
        stack.Children.Add(label);
        Canvas.SetLeft(stack, point.X - stack.Width / 2);
        Canvas.SetTop(stack, point.Y - 18);
        canvas.Children.Add(stack);
        return canvas;
    }

    private static Geometry CreateSegment(double start, double end, double innerRadius, double outerRadius)
    {
        const double corner = 11;
        const double outerAngle = 4.2;
        const double innerAngle = 6.8;
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            path.BeginFigure(Polar(outerRadius, start + outerAngle), isFilled: true, isClosed: true);
            path.ArcTo(Polar(outerRadius, end - outerAngle), new WpfSize(outerRadius, outerRadius),
                0, false, SweepDirection.Clockwise, true, false);
            path.QuadraticBezierTo(Polar(outerRadius, end), Polar(outerRadius - corner, end), true, true);
            path.LineTo(Polar(innerRadius + corner, end), true, false);
            path.QuadraticBezierTo(Polar(innerRadius, end), Polar(innerRadius, end - innerAngle), true, true);
            path.ArcTo(Polar(innerRadius, start + innerAngle), new WpfSize(innerRadius, innerRadius),
                0, false, SweepDirection.Counterclockwise, true, false);
            path.QuadraticBezierTo(Polar(innerRadius, start), Polar(innerRadius + corner, start), true, true);
            path.LineTo(Polar(outerRadius - corner, start), true, false);
            path.QuadraticBezierTo(Polar(outerRadius, start), Polar(outerRadius, start + outerAngle), true, true);
        }

        geometry.Freeze();
        return geometry;
    }

    private static WpfPoint Polar(double radius, double angle)
    {
        var radians = angle * Math.PI / 180;
        return new WpfPoint(Center.X + radius * Math.Cos(radians), Center.Y + radius * Math.Sin(radians));
    }
}

public sealed class WheelSegment : WpfButton
{
    public static readonly DependencyProperty ShapeProperty = DependencyProperty.Register(
        nameof(Shape), typeof(Geometry), typeof(WheelSegment));

    public static readonly DependencyProperty HitAreaProperty = DependencyProperty.Register(
        nameof(HitArea), typeof(Geometry), typeof(WheelSegment));

    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected), typeof(bool), typeof(WheelSegment));

    private FrameworkElement? _artwork;
    private FrameworkElement? _highlight;
    private readonly ScaleTransform _scale = new(1, 1);
    private readonly RotateTransform _turn = new();
    private readonly TranslateTransform _move = new();

    public Geometry Shape
    {
        get => (Geometry)GetValue(ShapeProperty);
        set => SetValue(ShapeProperty, value);
    }

    public Geometry HitArea
    {
        get => (Geometry)GetValue(HitAreaProperty);
        set => SetValue(HitAreaProperty, value);
    }

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    internal WpfPoint ArtworkOrigin { get; set; }
    internal Vector EntranceOffset { get; set; }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _artwork = GetTemplateChild("Artwork") as FrameworkElement;
        _highlight = GetTemplateChild("Highlight") as FrameworkElement;
        if (_artwork is not null)
        {
            _artwork.RenderTransformOrigin = ArtworkOrigin;
            _artwork.RenderTransform = new TransformGroup { Children = { _scale, _turn, _move } };
        }

        UpdateHighlight(animate: false);
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == IsMouseOverProperty || e.Property == IsPressedProperty || e.Property == IsSelectedProperty)
        {
            UpdateHighlight(animate: true);
        }
    }

    internal void Reveal(bool animate, int delay, double turn)
    {
        ApplyTemplate();
        _artwork?.BeginAnimation(OpacityProperty, animate ? NavigationMotion.Reveal(0.10, 1, 150, delay) : null);
        _move.BeginAnimation(TranslateTransform.XProperty,
            animate ? NavigationMotion.Settle(EntranceOffset.X, 0, -EntranceOffset.X * 0.08, 225, delay) : null);
        _move.BeginAnimation(TranslateTransform.YProperty,
            animate ? NavigationMotion.Settle(EntranceOffset.Y, 0, -EntranceOffset.Y * 0.08, 225, delay) : null);
        _turn.BeginAnimation(RotateTransform.AngleProperty,
            animate ? NavigationMotion.Settle(turn * 3, 0, -turn * 0.25, 225, delay) : null);
    }

    private void UpdateHighlight(bool animate)
    {
        if (_highlight is null)
        {
            return;
        }

        var highlight = IsPressed || IsSelected ? 1.0 : IsMouseOver
            ? SystemParameters.HighContrast ? 1 : 0.82
            : 0;
        if (!animate || !SystemParameters.ClientAreaAnimation)
        {
            _highlight.BeginAnimation(OpacityProperty, null);
            _highlight.Opacity = highlight;
            _scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            return;
        }

        var duration = IsPressed ? 75 : IsMouseOver ? 135 : 175;
        var scale = IsPressed ? 0.978 : IsMouseOver ? 1.018 : 1;
        _highlight.BeginAnimation(OpacityProperty, NavigationMotion.EaseTo(highlight, duration));
        _scale.BeginAnimation(ScaleTransform.ScaleXProperty, NavigationMotion.EaseTo(scale, duration));
        _scale.BeginAnimation(ScaleTransform.ScaleYProperty, NavigationMotion.EaseTo(scale, duration));
    }
}
