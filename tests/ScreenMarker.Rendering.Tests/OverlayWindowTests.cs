using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Rendering.Wpf.Monitors;
using ScreenMarker.Rendering.Wpf.Native;
using ScreenMarker.Rendering.Wpf.Overlay;

namespace ScreenMarker.Rendering.Tests;

public sealed class OverlayWindowTests
{
    [Fact]
    public void SetInteractive_UsesNearlyTransparentInputSurface()
    {
        RunOnStaThread(() =>
        {
            var window = new OverlayWindow(CreateMonitor(), new NoOpOverlayWindowNativeService());
            var contentRoot = Assert.IsType<Grid>(window.Content);

            AssertBrushAlpha(contentRoot.Background, expectedAlpha: 0);
            Assert.False(window.IsHitTestVisible);
            Assert.False(window.Focusable);

            window.SetInteractive(isInteractive: true);

            AssertBrushAlpha(contentRoot.Background, expectedAlpha: 1);
            Assert.True(window.IsHitTestVisible);
            Assert.True(window.Focusable);

            window.SetInteractive(isInteractive: false);

            AssertBrushAlpha(contentRoot.Background, expectedAlpha: 0);
            Assert.False(window.IsHitTestVisible);
            Assert.False(window.Focusable);

            window.Close();
        });
    }

    private static DisplayMonitor CreateMonitor()
    {
        var bounds = new CanvasRect(0, 0, 1920, 1080);
        return new DisplayMonitor(
            "DISPLAY1",
            bounds,
            bounds,
            DpiScaleX: 1,
            DpiScaleY: 1,
            IsPrimary: true);
    }

    private static void AssertBrushAlpha(Brush brush, byte expectedAlpha)
    {
        var solidBrush = Assert.IsType<SolidColorBrush>(brush);
        Assert.Equal(expectedAlpha, solidBrush.Color.A);
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? exception = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                exception = ex;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (exception is not null)
        {
            ExceptionDispatchInfo.Capture(exception).Throw();
        }
    }

    private sealed class NoOpOverlayWindowNativeService : IOverlayWindowNativeService
    {
        public void ApplyIdleOverlayStyles(Window window)
        {
        }

        public void ApplyInteractiveOverlayStyles(Window window)
        {
        }
    }
}
