using System.Globalization;

namespace ClassicSudoku.Converters;

public sealed class IntToStreakColorConverter : IValueConverter
{
    private static readonly Color Active = Color.FromArgb("#EFAE27");
    private static readonly Color Inactive = Color.FromArgb("#2A2A48");

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var streak = value is int intValue ? intValue : 0;
        var index = 0;

        if (parameter is int intParameter)
        {
            index = intParameter;
        }
        else if (parameter is string text && int.TryParse(text, out var parsed))
        {
            index = parsed;
        }

        return index < streak ? Active : Inactive;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
