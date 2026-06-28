namespace ScreenMarker.App.ViewModels;

public sealed class ThicknessPaletteItem
{
    public ThicknessPaletteItem(string name, double thickness)
    {
        Name = name;
        Thickness = thickness;
    }

    public string Name { get; }

    public double Thickness { get; }

    public string ToolTip => $"{Name} pen - {Thickness:0.#} px";
}
