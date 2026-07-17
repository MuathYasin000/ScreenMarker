using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Input;
using ScreenMarker.Rendering.Wpf.Input;
using ScreenMarker.Rendering.Wpf.Notebook;
using ScreenMarker.Rendering.Wpf.Overlay;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Tests;

public sealed class OverlayDrawingControllerTests
{
    [Fact]
    public void InputCaptureStateChanged_RaisesOnlyWhenDrawingShieldActivatesOrDeactivates()
    {
        using var controller = CreateController();
        var states = new List<bool>();
        controller.InputCaptureStateChanged += (_, _) => states.Add(controller.IsInputCaptureActive);

        controller.ActivateFreehand();
        controller.ActivateLine();
        controller.ExitDrawingMode();
        controller.EnterNotebookMode();
        controller.ExitNotebookMode();

        Assert.Equal([true, false, true, false], states);
    }

    [Fact]
    public void AdjustDrawingThicknessByWheelDelta_IncreasesDecreasesAndClamps()
    {
        using var controller = CreateController();

        var increased = controller.AdjustDrawingThicknessByWheelDelta(120);
        var decreased = controller.AdjustDrawingThicknessByWheelDelta(-120);

        controller.SetDrawingThickness(1);
        var minimum = controller.AdjustDrawingThicknessByWheelDelta(-120);

        controller.SetDrawingThickness(96);
        var maximum = controller.AdjustDrawingThicknessByWheelDelta(120);

        Assert.Equal(5, increased);
        Assert.Equal(4, decreased);
        Assert.Equal(1, minimum);
        Assert.Equal(96, maximum);
    }

    [Fact]
    public void ToolCursorResources_CanLoadAsWpfCursors()
    {
        RunOnStaThread(() =>
        {
            var resourceNames = new[]
            {
                "ScreenMarker.Rendering.Wpf.Assets.Arrow.cur",
                "ScreenMarker.Rendering.Wpf.Assets.Eraser.cur",
                "ScreenMarker.Rendering.Wpf.Assets.Line.cur",
                "ScreenMarker.Rendering.Wpf.Assets.Pen.cur",
                "ScreenMarker.Rendering.Wpf.Assets.Rectangle.cur",
            };

            foreach (var resourceName in resourceNames)
            {
                using var stream = typeof(OverlayDrawingController).Assembly.GetManifestResourceStream(resourceName);

                Assert.NotNull(stream);
                Assert.NotNull(new Cursor(stream));
            }
        });
    }

    private static OverlayDrawingController CreateController()
    {
        return new OverlayDrawingController(
            new EmptyOverlayCoordinator(),
            new WpfDrawingElementRenderer(),
            NotebookThemeRegistry.CreateDefault());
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

    private sealed class EmptyOverlayCoordinator : IOverlayCoordinator
    {
#pragma warning disable CS0067
        public event EventHandler? WindowsChanged;
#pragma warning restore CS0067

        public int OverlayCount => 0;

        public IReadOnlyList<OverlayWindow> Windows => [];

        public void ShowOverlays()
        {
        }

        public void HideOverlays()
        {
        }

        public void RefreshOverlays()
        {
        }

        public void Dispose()
        {
        }
    }
}
