using Microsoft.Maui.Controls;
using System.Globalization;

namespace ClassicSudoku.Converters;

public sealed class IntToStarColorConverter : IValueConverter
{
    private static readonly Color ActiveStarColor = Color.FromArgb("#EFAE27");
    private static readonly Color FallbackInactiveStarColor = Color.FromArgb("#2A2A4A");

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var stars = value is int starCount ? starCount : 0;
        var index = ParseIndex(parameter);
        return index < stars ? ActiveStarColor : ResolveInactiveColor();
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    private static int ParseIndex(object? parameter)
    {
        if (parameter is int index)
        {
            return index;
        }

        if (parameter is string text && int.TryParse(text, out var parsed))
        {
            return parsed;
        }

        return 0;
    }

    private static Color ResolveInactiveColor()
    {
        if (Application.Current?.Resources is { } resources &&
            resources.TryGetValue("InactiveStarColor", out var resource) &&
            resource is Color color)
        {
            return color;
        }

        return FallbackInactiveStarColor;
    }
}
