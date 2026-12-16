using ClassicSudoku.Core.Enums;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassicSudoku.Core.Models;

public class SudokuCell : ObservableObject
{
    public int Row { get; init; }
    public int Col { get; init; }
    public int Column => Col;
    public int BoxIndex { get; init; }

    private int _value;
    public int Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }
    private bool _isGiven;
    public bool IsGiven
    {
        get => _isGiven;
        set => SetProperty(ref _isGiven, value);
    }
    private CellState _state;
    public CellState State
    {
        get => _state;
        set => SetProperty(ref _state, value);
    }
    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
    private bool _isErrorPulse;
    public bool IsErrorPulse
    {
        get => _isErrorPulse;
        set => SetProperty(ref _isErrorPulse, value);
    }
    private HashSet<int> _notes = new();
    public HashSet<int> Notes
    {
        get => _notes;
        set
        {
            if (SetProperty(ref _notes, value)) OnPropertyChanged(nameof(HasNotes));
        }
    }

    /// <summary>True when the value was revealed by a hint (earns no score).</summary>
    public bool IsHintFilled { get; set; }

    public bool IsEmpty => Value == 0;
    public bool HasNotes => Notes.Count > 0;
}
