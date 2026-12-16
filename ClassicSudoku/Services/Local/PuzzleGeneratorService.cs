using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;
using ClassicSudoku.Services.Validators;

namespace ClassicSudoku.Services.Local;

public class PuzzleGeneratorService
{
    private readonly SudokuValidator _validator;
    private readonly Random _random = new();

    private static readonly Dictionary<Difficulty, (int min, int max)> GivenCounts = new()
    {
        [Difficulty.Beginner] = (46, 50),
        [Difficulty.Easy] = (36, 45),
        [Difficulty.Medium] = (27, 35),
        [Difficulty.Hard] = (23, 26),
        [Difficulty.Expert] = (23, 28),
        [Difficulty.Extreme] = (22, 26)
    };

    public PuzzleGeneratorService(SudokuValidator validator)
    {
        _validator = validator;
    }

    public PuzzleRecord Generate(Difficulty difficulty)
    {
        var (puzzle, solution) = GenerateStrings(difficulty);
        return new PuzzleRecord
        {
            Difficulty = difficulty,
            Puzzle = puzzle,
            Solution = solution,
            CreatedAt = DateTime.UtcNow
        };
    }

    public (string puzzle, string solution) GenerateStrings(Difficulty difficulty)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var solution = GenerateFullBoard();
            var puzzle = RemoveCells(solution, difficulty);
            if (_validator.HasUniqueSolution(puzzle))
            {
                return (BoardToString(puzzle), BoardToString(solution));
            }
        }

        var fallback = GenerateFullBoard();
        return (BoardToString(fallback), BoardToString(fallback));
    }

    private int[,] GenerateFullBoard()
    {
        var board = new int[9, 9];
        FillDiagonalBoxes(board);
        SolveBacktrack(board);
        return board;
    }

    private void FillDiagonalBoxes(int[,] board)
    {
        for (var box = 0; box < 9; box += 3)
        {
            var values = Enumerable.Range(1, 9).ToArray();
            ShuffleArray(values);

            var index = 0;
            for (var row = box; row < box + 3; row++)
            {
                for (var col = box; col < box + 3; col++)
                {
                    board[row, col] = values[index++];
                }
            }
        }
    }

    private int[,] RemoveCells(int[,] solved, Difficulty difficulty)
    {
        var puzzle = (int[,])solved.Clone();
        var givenRange = GivenCounts[difficulty];
        var targetGiven = _random.Next(givenRange.min, givenRange.max + 1);
        var targetEmpties = 81 - targetGiven;

        var positions = Enumerable.Range(0, 81).ToArray();
        ShuffleArray(positions);

        var removed = 0;
        foreach (var position in positions)
        {
            if (removed >= targetEmpties)
            {
                break;
            }

            var row = position / 9;
            var col = position % 9;
            if (puzzle[row, col] == 0)
            {
                continue;
            }

            var backup = puzzle[row, col];
            puzzle[row, col] = 0;
            if (_validator.HasUniqueSolution(puzzle))
            {
                removed++;
            }
            else
            {
                puzzle[row, col] = backup;
            }
        }

        return puzzle;
    }

    private bool SolveBacktrack(int[,] board)
    {
        if (!TryFindEmpty(board, out var row, out var col))
        {
            return true;
        }

        var numbers = Enumerable.Range(1, 9).ToArray();
        ShuffleArray(numbers);
        foreach (var num in numbers)
        {
            if (_validator.IsValidPlacement(board, row, col, num))
            {
                board[row, col] = num;
                if (SolveBacktrack(board))
                {
                    return true;
                }

                board[row, col] = 0;
            }
        }

        return false;
    }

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

    private static string BoardToString(int[,] board)
    {
        var chars = new char[81];
        for (var i = 0; i < 81; i++)
        {
            chars[i] = (char)('0' + board[i / 9, i % 9]);
        }

        return new string(chars);
    }

    private static int[,] StringToBoard(string input)
    {
        if (input.Length != 81)
        {
            throw new ArgumentException("Board text must be 81 characters.", nameof(input));
        }

        var board = new int[9, 9];
        for (var i = 0; i < input.Length; i++)
        {
            board[i / 9, i % 9] = input[i] - '0';
        }

        return board;
    }

    private void ShuffleArray<T>(T[] array)
    {
        for (var i = array.Length - 1; i > 0; i--)
        {
            var j = _random.Next(i + 1);
            (array[i], array[j]) = (array[j], array[i]);
        }
    }
}
