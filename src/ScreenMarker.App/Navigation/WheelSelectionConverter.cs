using System.Globalization;
using System.Windows.Data;

namespace ScreenMarker.App.Navigation;

public sealed class WheelSelectionConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values is [var current, var option] && Equals(current, option);

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
