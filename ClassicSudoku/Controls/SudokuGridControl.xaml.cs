using System.Collections;
using System.Windows.Input;
using ClassicSudoku.Core.Models;

namespace ClassicSudoku.Controls;

public partial class SudokuGridControl : ContentView
{
    public static readonly BindableProperty CellsProperty = BindableProperty.Create(
        nameof(Cells),
        typeof(IEnumerable),
        typeof(SudokuGridControl),
        propertyChanged: OnCellsChanged);

    public static readonly BindableProperty CellTappedCommandProperty = BindableProperty.Create(
        nameof(CellTappedCommand),
        typeof(ICommand),
        typeof(SudokuGridControl));

    private readonly SudokuBoardDrawable _drawable = new();
    private SudokuCell[]? _cellArray;

    public SudokuGridControl()
    {
        InitializeComponent();
        BoardView.Drawable = _drawable;
    }

    public IEnumerable? Cells
    {
        get => (IEnumerable?)GetValue(CellsProperty);
        set => SetValue(CellsProperty, value);
    }

    public ICommand? CellTappedCommand
    {
        get => (ICommand?)GetValue(CellTappedCommandProperty);
        set => SetValue(CellTappedCommandProperty, value);
    }

    public void RefreshVisual()
    {
        BoardView.Invalidate();
    }

    private void ApplyCells(IEnumerable? cells)
    {
        if (cells == null) return;
        
        if (_cellArray != null)
        {
            foreach (var cell in _cellArray)
            {
                cell.PropertyChanged -= OnCellPropertyChanged;
            }
        }

        _cellArray = cells.Cast<SudokuCell>().ToArray();
        foreach (var cell in _cellArray)
        {
            cell.PropertyChanged += OnCellPropertyChanged;
        }

        _drawable.UpdateCells(cells);
        BoardView.Invalidate();
    }

    private void OnCellPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() => BoardView.Invalidate());
    }

    private void OnBoardTapped(object? sender, TappedEventArgs e)
    {
        var point = e.GetPosition(BoardView);
        if (point == null) return;

        var width = BoardView.Width;
        var height = BoardView.Height;
        var boardSize = Math.Min(width, height);
        if (boardSize <= 0)
        {
            return;
        }

        var cellSize = boardSize / 9;

        int col = (int)(point.Value.X / cellSize);
        int row = (int)(point.Value.Y / cellSize);

        if (row >= 0 && row < 9 && col >= 0 && col < 9)
        {
            var index = row * 9 + col;
            if (_cellArray != null && index < _cellArray.Length)
            {
                var cell = _cellArray[index];
                if (CellTappedCommand?.CanExecute(cell) == true)
                {
                    CellTappedCommand.Execute(cell);
                }
            }
        }
    }

    private static void OnCellsChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var control = (SudokuGridControl)bindable;
        control.ApplyCells(newValue as IEnumerable);
    }
}
