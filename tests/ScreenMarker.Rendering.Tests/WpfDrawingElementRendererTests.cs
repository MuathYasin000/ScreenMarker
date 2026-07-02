using System.Runtime.ExceptionServices;
using System.Threading;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Tests;

public sealed class WpfDrawingElementRendererTests
{
    [Fact]
    public void RenderStrokePreview_WithSinglePointDrawsVisibleDot()
    {
        RunOnStaThread(() =>
        {
            var renderer = new WpfDrawingElementRenderer();

            var visual = renderer.RenderStrokePreview(
                [new CanvasPoint(10, 10)],
                DrawingStyle.Default,
                originX: 0,
                originY: 0);

            Assert.False(visual.ContentBounds.IsEmpty);
            Assert.True(visual.ContentBounds.Width > 0);
            Assert.True(visual.ContentBounds.Height > 0);
        });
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
}
