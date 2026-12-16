using System.Globalization;

namespace ClassicSudoku.Converters;

/// <summary>true -> fully opaque, false -> dimmed (used for Undo/Redo availability).</summary>
public class DimWhenFalseConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? 1.0 : 0.4;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
