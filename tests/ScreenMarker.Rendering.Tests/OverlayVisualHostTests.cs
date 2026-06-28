using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Media;
using ScreenMarker.Core.Drawing;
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

    [Fact]
    public void SetDrawingElements_BatchesLargeFinalizedSceneIntoLayerVisuals()
    {
        RunOnStaThread(() =>
        {
            var host = new OverlayVisualHost();
            var renderer = new WpfDrawingElementRenderer();
            var elements = CreateLineElements(5_000);

            host.SetDrawingElements(elements, renderer, originX: 0, originY: 0, activePreview: null);

            var expectedLayerCount = (int)Math.Ceiling(elements.Count / (double)OverlayVisualHost.ElementsPerFinalizedLayer);
            Assert.Equal(expectedLayerCount, VisualTreeHelper.GetChildrenCount(host));
        });
    }

    [Fact]
    public void SetDrawingElements_ReusesUnchangedFinalizedLayers()
    {
        RunOnStaThread(() =>
        {
            var host = new OverlayVisualHost();
            var renderer = new WpfDrawingElementRenderer();
            var firstElements = CreateLineElements(OverlayVisualHost.ElementsPerFinalizedLayer + 1);
            host.SetDrawingElements(firstElements, renderer, originX: 0, originY: 0, activePreview: null);
            var firstLayer = VisualTreeHelper.GetChild(host, 0);

            var appended = firstElements.Concat(CreateLineElements(1, startIndex: firstElements.Count)).ToArray();
            host.SetDrawingElements(appended, renderer, originX: 0, originY: 0, activePreview: null);

            Assert.Same(firstLayer, VisualTreeHelper.GetChild(host, 0));
            Assert.Equal(2, VisualTreeHelper.GetChildrenCount(host));
        });
    }

    [Fact]
    public void SetDrawingElements_AppendsPreviewAfterBatchedFinalizedLayers()
    {
        RunOnStaThread(() =>
        {
            var host = new OverlayVisualHost();
            var renderer = new WpfDrawingElementRenderer();
            var elements = CreateLineElements(OverlayVisualHost.ElementsPerFinalizedLayer + 1);
            var preview = new DrawingVisual();

            host.SetDrawingElements(elements, renderer, originX: 0, originY: 0, activePreview: preview);

            Assert.Equal(3, VisualTreeHelper.GetChildrenCount(host));
            Assert.Same(preview, VisualTreeHelper.GetChild(host, 2));
        });
    }

    [Fact]
    public void RenderActivePreview_ReusesPreviewVisualInPlace()
    {
        RunOnStaThread(() =>
        {
            var host = new OverlayVisualHost();
            var finalized = new DrawingVisual();
            host.SetVisuals([finalized], activePreview: null);

            var firstPreview = host.RenderActivePreview(context =>
                context.DrawLine(new Pen(Brushes.Red, 2), new System.Windows.Point(0, 0), new System.Windows.Point(10, 10)));

            Assert.Equal(2, VisualTreeHelper.GetChildrenCount(host));
            Assert.Same(finalized, VisualTreeHelper.GetChild(host, 0));
            Assert.Same(firstPreview, VisualTreeHelper.GetChild(host, 1));

            var secondPreview = host.RenderActivePreview(context =>
                context.DrawLine(new Pen(Brushes.Blue, 4), new System.Windows.Point(10, 0), new System.Windows.Point(20, 10)));

            Assert.Same(firstPreview, secondPreview);
            Assert.Equal(2, VisualTreeHelper.GetChildrenCount(host));
            Assert.Same(finalized, VisualTreeHelper.GetChild(host, 0));
            Assert.Same(secondPreview, VisualTreeHelper.GetChild(host, 1));

            host.ClearActivePreview();

            Assert.Equal(1, VisualTreeHelper.GetChildrenCount(host));
            Assert.Same(finalized, VisualTreeHelper.GetChild(host, 0));
        });
    }

    [Fact]
    public void AppendActivePreviewChunk_KeepsTailPreviewLastAndClearRemovesChunks()
    {
        RunOnStaThread(() =>
        {
            var host = new OverlayVisualHost();
            var finalized = new DrawingVisual();
            var firstChunk = new DrawingVisual();
            var secondChunk = new DrawingVisual();
            host.SetVisuals([finalized], activePreview: null);

            var tailPreview = host.RenderActivePreview(context =>
                context.DrawLine(new Pen(Brushes.Red, 2), new System.Windows.Point(0, 0), new System.Windows.Point(10, 10)));

            host.AppendActivePreviewChunk(firstChunk);
            host.AppendActivePreviewChunk(secondChunk);

            Assert.Equal(4, VisualTreeHelper.GetChildrenCount(host));
            Assert.Same(finalized, VisualTreeHelper.GetChild(host, 0));
            Assert.Same(firstChunk, VisualTreeHelper.GetChild(host, 1));
            Assert.Same(secondChunk, VisualTreeHelper.GetChild(host, 2));
            Assert.Same(tailPreview, VisualTreeHelper.GetChild(host, 3));

            host.ClearActivePreview();

            Assert.Equal(1, VisualTreeHelper.GetChildrenCount(host));
            Assert.Same(finalized, VisualTreeHelper.GetChild(host, 0));
        });
    }

    private static IReadOnlyList<LineElement> CreateLineElements(int count, int startIndex = 0)
    {
        return Enumerable.Range(startIndex, count)
            .Select(index => new LineElement(
                Guid.NewGuid(),
                new CanvasPoint(index, index),
                new CanvasPoint(index + 1, index + 1),
                DrawingStyle.Default,
                new DrawingElementMetadata(DateTimeOffset.UnixEpoch)))
            .ToArray();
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
