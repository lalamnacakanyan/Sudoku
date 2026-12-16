namespace ClassicSudoku.Core.Models;

public class SudokuBoard
{
    public SudokuCell[,] Cells { get; }
    public string PuzzleString { get; }
    public string SolutionString { get; }

    public SudokuBoard(string puzzle, string solution)
    {
        if (puzzle.Length != 81)
        {
            throw new ArgumentException("Puzzle must be 81 characters.", nameof(puzzle));
        }

        if (solution.Length != 81)
        {
            throw new ArgumentException("Solution must be 81 characters.", nameof(solution));
        }

        PuzzleString = puzzle;
        SolutionString = solution;
        Cells = new SudokuCell[9, 9];

        for (var row = 0; row < 9; row++)
        {
            for (var col = 0; col < 9; col++)
            {
                var value = puzzle[row * 9 + col] - '0';
                Cells[row, col] = new SudokuCell
                {
                    Row = row,
                    Col = col,
                    BoxIndex = (row / 3) * 3 + (col / 3),
                    Value = value,
                    IsGiven = value > 0,
                    State = value > 0 ? Core.Enums.CellState.Given : Core.Enums.CellState.Empty
                };
            }
        }
    }

    public SudokuCell GetCell(int row, int col) => Cells[row, col];

    public IEnumerable<SudokuCell> GetRowCells(int row)
    {
        for (var col = 0; col < 9; col++)
        {
            yield return Cells[row, col];
        }
    }

    public IEnumerable<SudokuCell> GetColumnCells(int col)
    {
        for (var row = 0; row < 9; row++)
        {
            yield return Cells[row, col];
        }
    }

    public IEnumerable<SudokuCell> GetBoxCells(int boxIndex)
    {
        var startRow = (boxIndex / 3) * 3;
        var startCol = (boxIndex % 3) * 3;
        for (var row = startRow; row < startRow + 3; row++)
        {
            for (var col = startCol; col < startCol + 3; col++)
            {
                yield return Cells[row, col];
            }
        }
    }

    public IEnumerable<SudokuCell> GetPeerCells(int row, int col)
    {
        var self = Cells[row, col];
        return GetRowCells(row)
            .Concat(GetColumnCells(col))
            .Concat(GetBoxCells(self.BoxIndex))
            .Where(c => c != self)
            .Distinct();
    }

    public string ToBoardString()
    {
        var chars = new char[81];
        var index = 0;
        for (var row = 0; row < 9; row++)
        {
            for (var col = 0; col < 9; col++)
            {
                chars[index++] = (char)('0' + Cells[row, col].Value);
            }
        }

        return new string(chars);
    }

    public int EmptyCellCount
    {
        get
        {
            var count = 0;
            for (var row = 0; row < 9; row++)
            {
                for (var col = 0; col < 9; col++)
                {
                    if (Cells[row, col].IsEmpty)
                    {
                        count++;
                    }
                }
            }

            return count;
        }
    }
}
