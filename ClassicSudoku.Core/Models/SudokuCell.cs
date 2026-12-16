using ClassicSudoku.Core.Enums;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassicSudoku.Core.Models;

public partial class SudokuCell : ObservableObject
{
    public int Row { get; init; }
    public int Col { get; init; }
    public int Column => Col;
    public int BoxIndex { get; init; }

    [ObservableProperty] private int value;
    [ObservableProperty] private bool isGiven;
    [ObservableProperty] private CellState state;
    [ObservableProperty] private bool isSelected;
    [ObservableProperty] private bool isErrorPulse;
    [ObservableProperty] private HashSet<int> notes = new();

    /// <summary>True when the value was revealed by a hint (earns no score).</summary>
    public bool IsHintFilled { get; set; }

    public bool IsEmpty => Value == 0;
    public bool HasNotes => Notes.Count > 0;

    partial void OnNotesChanged(HashSet<int> value)
    {
        OnPropertyChanged(nameof(HasNotes));
    }
}
