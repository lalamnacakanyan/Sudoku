using ClassicSudoku.Core.Enums;
using System.Globalization;

namespace ClassicSudoku.Converters;

public class CellTextColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var resources = Application.Current!.Resources;
        if (value is not CellTextColorInput input)
        {
            return (Color)resources["UserNumberColor"];
        }

        if (input.IsGiven)
        {
            return (Color)resources["GivenNumberColor"];
        }

        return input.State == CellState.Error
            ? (Color)resources["ErrorNumberColor"]
            : (Color)resources["UserNumberColor"];
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed record CellTextColorInput(bool IsGiven, CellState State);