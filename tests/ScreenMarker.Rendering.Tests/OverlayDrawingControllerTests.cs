using ScreenMarker.Rendering.Wpf.Input;
using ScreenMarker.Rendering.Wpf.Notebook;
using ScreenMarker.Rendering.Wpf.Overlay;
using ScreenMarker.Rendering.Wpf.Rendering;

namespace ScreenMarker.Rendering.Tests;

public sealed class OverlayDrawingControllerTests
{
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

    private static OverlayDrawingController CreateController()
    {
        return new OverlayDrawingController(
            new EmptyOverlayCoordinator(),
            new WpfDrawingElementRenderer(),
            NotebookThemeRegistry.CreateDefault());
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
