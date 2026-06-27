using System.Windows;
using System.Windows.Media;

namespace ScreenMarker.Rendering.Wpf.Notebook;

public interface INotebookTheme
{
    NotebookThemeDescriptor Descriptor { get; }

    void Draw(DrawingContext context, Size size);
}
