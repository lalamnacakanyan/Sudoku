using System.Globalization;

namespace ClassicSudoku.Converters;

public class MistakeColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not int mistakeCount)
        {
            return (Color)Application.Current!.Resources["GridInner"];
        }

        var index = 0;
        if (parameter is not null)
        {
            int.TryParse(parameter.ToString(), out index);
        }

        return index > 0 && index <= mistakeCount
            ? (Color)Application.Current!.Resources["MistakeColor"]
            : (Color)Application.Current!.Resources["GridInner"];
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
