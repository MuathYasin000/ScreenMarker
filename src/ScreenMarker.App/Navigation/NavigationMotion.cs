using System.Windows.Media.Animation;

namespace ScreenMarker.App.Navigation;

internal static class NavigationMotion
{
    public static DoubleAnimation EaseTo(double value, int milliseconds, double? from = null, EasingMode easing = EasingMode.EaseOut) =>
        new(value, TimeSpan.FromMilliseconds(milliseconds))
        {
            From = from,
            EasingFunction = new CubicEase { EasingMode = easing },
        };

    public static DoubleAnimationUsingKeyFrames Reveal(double from, double to, int duration, int delay)
    {
        var animation = Enter(from, delay);
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(to, At(delay + duration), new CubicEase()));
        return animation;
    }

    public static DoubleAnimationUsingKeyFrames Settle(double from, double to, double beyond, int duration, int delay)
    {
        var animation = Enter(from, delay);
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(beyond, At(delay + duration * 0.76),
            new CubicEase { EasingMode = EasingMode.EaseOut }));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(to, At(delay + duration),
            new SineEase { EasingMode = EasingMode.EaseInOut }));
        return animation;
    }

    private static DoubleAnimationUsingKeyFrames Enter(double from, int delay)
    {
        var animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, At(0)));
        if (delay > 0)
        {
            animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(from, At(delay)));
        }

        return animation;
    }

    private static KeyTime At(double milliseconds) => KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(milliseconds));
}
