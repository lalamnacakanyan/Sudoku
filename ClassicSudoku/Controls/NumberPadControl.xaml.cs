using System.Collections;
using System.Windows.Input;

namespace ClassicSudoku.Controls;

public partial class NumberPadControl : ContentView
{
    public static readonly BindableProperty NumberPadItemsProperty = BindableProperty.Create(
        nameof(NumberPadItems),
        typeof(IEnumerable),
        typeof(NumberPadControl));

    public static readonly BindableProperty NumberTappedCommandProperty = BindableProperty.Create(
        nameof(NumberTappedCommand),
        typeof(ICommand),
        typeof(NumberPadControl));

    public NumberPadControl()
    {
        InitializeComponent();
    }

    public IEnumerable? NumberPadItems
    {
        get => (IEnumerable?)GetValue(NumberPadItemsProperty);
        set => SetValue(NumberPadItemsProperty, value);
    }

    public ICommand? NumberTappedCommand
    {
        get => (ICommand?)GetValue(NumberTappedCommandProperty);
        set => SetValue(NumberTappedCommandProperty, value);
    }
}