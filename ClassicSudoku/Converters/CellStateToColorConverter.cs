using ClassicSudoku.Core.Enums;
using System.Globalization;

namespace ClassicSudoku.Converters;

public class CellStateToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var resources = Application.Current!.Resources;
        if (value is not CellState state)
        {
            return (Color)resources["CellDefaultBg"];
        }

        return state switch
        {
            CellState.Error => (Color)resources["CellErrorBg"],
            CellState.SameNumber => (Color)resources["CellSameNumberBg"],
            CellState.Highlighted => (Color)resources["CellHighlightBg"],
            CellState.Given => (Color)resources["CellGivenBg"],
            _ => (Color)resources["CellDefaultBg"]
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}