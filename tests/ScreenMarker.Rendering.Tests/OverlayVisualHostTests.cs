using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Media;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Tests;

public sealed class OverlayVisualHostTests
{
    [Fact]
    public void SetActivePreview_ReplacesPreviewWithoutRemovingFinalizedVisuals()
    {
        RunOnStaThread(() =>
        {
            var host = new OverlayVisualHost();
            var finalized = new DrawingVisual();
            var firstPreview = new DrawingVisual();
            var secondPreview = new DrawingVisual();

            host.SetVisuals([finalized], firstPreview);

            Assert.Equal(2, VisualTreeHelper.GetChildrenCount(host));
            Assert.Same(finalized, VisualTreeHelper.GetChild(host, 0));
            Assert.Same(firstPreview, VisualTreeHelper.GetChild(host, 1));

            host.SetActivePreview(secondPreview);

            Assert.Equal(2, VisualTreeHelper.GetChildrenCount(host));
            Assert.Same(finalized, VisualTreeHelper.GetChild(host, 0));
            Assert.Same(secondPreview, VisualTreeHelper.GetChild(host, 1));

            host.SetActivePreview(null);

            Assert.Equal(1, VisualTreeHelper.GetChildrenCount(host));
            Assert.Same(finalized, VisualTreeHelper.GetChild(host, 0));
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
