using System.Globalization;

namespace ClassicSudoku.Converters;

public class BoolToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var isTrue = value is bool boolValue && boolValue;
        return isTrue
            ? (Color)Application.Current!.Resources["PrimaryLightColor"]
            : Colors.Transparent;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}