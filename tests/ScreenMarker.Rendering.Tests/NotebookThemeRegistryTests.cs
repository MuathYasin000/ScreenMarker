using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using ScreenMarker.Rendering.Wpf.Notebook;

namespace ScreenMarker.Rendering.Tests;

public sealed class NotebookThemeRegistryTests
{
    [Fact]
    public void GetRequired_ReturnsThemeByIdCaseInsensitively()
    {
        var theme = new TestNotebookTheme("ruled", "Ruled");
        var registry = new NotebookThemeRegistry([theme]);

        Assert.Same(theme, registry.GetRequired("RULED"));
    }

    [Fact]
    public void GetRequired_RejectsUnknownTheme()
    {
        var registry = new NotebookThemeRegistry([new TestNotebookTheme("ruled", "Ruled")]);

        Assert.Throws<KeyNotFoundException>(() => registry.GetRequired("missing"));
    }

    [Fact]
    public void Constructor_RejectsDuplicateThemeIds()
    {
        var first = new TestNotebookTheme("ruled", "Ruled");
        var second = new TestNotebookTheme("RULED", "Ruled Copy");

        Assert.Throws<InvalidOperationException>(() => new NotebookThemeRegistry([first, second]));
    }

    [Fact]
    public void DefaultRuledTheme_DrawsOpaqueNotebookSurface()
    {
        RunOnStaThread(() =>
        {
            var theme = new DefaultRuledNotebookTheme();
            var visual = new DrawingVisual();

            using (var context = visual.RenderOpen())
            {
                theme.Draw(context, new Size(800, 600));
            }

            Assert.Equal("ruled", theme.Descriptor.Id);
            Assert.True(theme.Descriptor.RuleSpacing > 0);
            Assert.True(theme.Descriptor.MarginOffset > 0);
            Assert.True(visual.Drawing.Bounds.Width >= 800);
            Assert.True(visual.Drawing.Bounds.Height >= 600);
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

    private sealed class TestNotebookTheme : INotebookTheme
    {
        public TestNotebookTheme(string id, string displayName)
        {
            Descriptor = new NotebookThemeDescriptor(id, displayName, ruleSpacing: 32, marginOffset: 72);
        }

        public NotebookThemeDescriptor Descriptor { get; }

        public void Draw(DrawingContext context, Size size)
        {
        }
    }
}
