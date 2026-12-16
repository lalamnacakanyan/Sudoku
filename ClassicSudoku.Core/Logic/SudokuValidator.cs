namespace ClassicSudoku.Core.Logic;

public class SudokuValidator
{
    public bool IsValidPlacement(int[,] board, int row, int col, int value)
    {
        if (value is < 1 or > 9 || row is < 0 or > 8 || col is < 0 or > 8)
        {
            return false;
        }

        for (var i = 0; i < 9; i++)
        {
            if (i != col && board[row, i] == value)
            {
                return false;
            }

            if (i != row && board[i, col] == value)
            {
                return false;
            }
        }

        var boxRow = (row / 3) * 3;
        var boxCol = (col / 3) * 3;
        for (var r = boxRow; r < boxRow + 3; r++)
        {
            for (var c = boxCol; c < boxCol + 3; c++)
            {
                if ((r != row || c != col) && board[r, c] == value)
                {
                    return false;
                }
            }
        }

        return true;
    }

    public bool IsBoardSolved(int[,] board)
    {
        for (var i = 0; i < 9; i++)
        {
            if (!IsSetComplete(GetRow(board, i)) || !IsSetComplete(GetColumn(board, i)))
            {
                return false;
            }
        }

        for (var boxIndex = 0; boxIndex < 9; boxIndex++)
        {
            if (!IsSetComplete(GetBox(board, boxIndex)))
            {
                return false;
            }
        }

        return true;
    }

    public List<(int row, int col)> GetConflictingCells(int[,] board, int row, int col)
    {
        var value = board[row, col];
        var conflicts = new HashSet<(int row, int col)>();
        if (value == 0)
        {
            return new List<(int row, int col)>();
        }

        for (var i = 0; i < 9; i++)
        {
            if (i != col && board[row, i] == value)
            {
                conflicts.Add((row, i));
            }

            if (i != row && board[i, col] == value)
            {
                conflicts.Add((i, col));
            }
        }

        var boxRow = (row / 3) * 3;
        var boxCol = (col / 3) * 3;
        for (var r = boxRow; r < boxRow + 3; r++)
        {
            for (var c = boxCol; c < boxCol + 3; c++)
            {
                if ((r != row || c != col) && board[r, c] == value)
                {
                    conflicts.Add((r, c));
                }
            }
        }

        return conflicts.ToList();
    }

    public bool IsNumberCompletedInRow(int[,] board, int row, int number)
    {
        for (var col = 0; col < 9; col++)
        {
            if (board[row, col] == number)
            {
                return true;
            }
        }

        return false;
    }

    public bool IsNumberCompletedInColumn(int[,] board, int col, int number)
    {
        for (var row = 0; row < 9; row++)
        {
            if (board[row, col] == number)
            {
                return true;
            }
        }

        return false;
    }

    public bool IsNumberCompletedInBox(int[,] board, int boxIndex, int number)
    {
        var startRow = (boxIndex / 3) * 3;
        var startCol = (boxIndex % 3) * 3;
        for (var row = startRow; row < startRow + 3; row++)
        {
            for (var col = startCol; col < startCol + 3; col++)
            {
                if (board[row, col] == number)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public int GetRemainingCount(int[,] board, int number)
    {
        var count = 0;
        for (var row = 0; row < 9; row++)
        {
            for (var col = 0; col < 9; col++)
            {
                if (board[row, col] == number)
                {
                    count++;
                }
            }
        }

        return Math.Max(0, 9 - count);
    }

    public bool HasUniqueSolution(int[,] puzzle)
        => SudokuSolver.CountSolutions(SudokuSolver.ToFlat(puzzle), 2) == 1;

    public int CountSolutions(int[,] puzzle, int limit = 2)
        => SudokuSolver.CountSolutions(SudokuSolver.ToFlat(puzzle), limit);

    private static bool TryFindEmpty(int[,] board, out int row, out int col)
    {
        for (row = 0; row < 9; row++)
        {
            for (col = 0; col < 9; col++)
            {
                if (board[row, col] == 0)
                {
                    return true;
                }
            }
        }

        row = -1;
        col = -1;
        return false;
    }

    private static IEnumerable<int> GetRow(int[,] board, int row)
    {
        for (var col = 0; col < 9; col++)
        {
            yield return board[row, col];
        }
    }

    private static IEnumerable<int> GetColumn(int[,] board, int col)
    {
        for (var row = 0; row < 9; row++)
        {
            yield return board[row, col];
        }
    }

    private static IEnumerable<int> GetBox(int[,] board, int boxIndex)
    {
        var startRow = (boxIndex / 3) * 3;
        var startCol = (boxIndex % 3) * 3;
        for (var row = startRow; row < startRow + 3; row++)
        {
            for (var col = startCol; col < startCol + 3; col++)
            {
                yield return board[row, col];
            }
        }
    }

    private static bool IsSetComplete(IEnumerable<int> values)
    {
        var seen = new bool[10];
        foreach (var value in values)
        {
            if (value is < 1 or > 9 || seen[value])
            {
                return false;
            }

            seen[value] = true;
        }

        return true;
    }
}
