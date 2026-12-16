using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Enums;

namespace ClassicSudoku.Core.Logic;

public sealed record GeneratedPuzzle(Difficulty Difficulty, string Puzzle, string Solution, PuzzleRating Rating);

/// <summary>
/// Generates puzzles with exactly one solution. Difficulty is controlled by (1) the number of clues,
/// which falls in a non-overlapping range per level, and (2) whether the puzzle can be finished with
/// singles only (required for Beginner..Medium, forbidden for Hard..Extreme).
/// </summary>
public sealed class SudokuGenerator
{
    private const int MaxAttempts = 5000;
    private readonly Random _random;

    public SudokuGenerator(Random? random = null) => _random = random ?? new Random();

    public GeneratedPuzzle Generate(Difficulty difficulty)
    {
        var (minGiven, maxGiven) = GameConstants.GivenCellRangeByDifficulty[difficulty];

        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var solution = GenerateFullGrid();
            var target = _random.Next(minGiven, maxGiven + 1);
            var puzzle = RemoveCells(solution, target);

            var clues = puzzle.Count(v => v != 0);
            if (clues < minGiven || clues > maxGiven) continue;

            var rating = SudokuSolver.Rate(puzzle);
            if (GameConstants.RequiresSinglesOnly(difficulty) && !rating.SolvableBySingles) continue;
            if (GameConstants.RequiresAdvancedTechnique(difficulty) && rating.SolvableBySingles) continue;

            return new GeneratedPuzzle(difficulty, ToString(puzzle), ToString(solution), rating);
        }

        throw new InvalidOperationException($"Could not generate a {difficulty} puzzle within {MaxAttempts} attempts.");
    }

    private int[] GenerateFullGrid()
    {
        var grid = new int[81];
        // Seed the diagonal boxes (independent), then complete by randomized backtracking.
        for (var box = 0; box < 9; box += 3)
        {
            var digits = Enumerable.Range(1, 9).ToArray();
            Shuffle(digits);
            var k = 0;
            for (var r = box; r < box + 3; r++)
                for (var c = box; c < box + 3; c++)
                    grid[r * 9 + c] = digits[k++];
        }

        if (!Fill(grid)) throw new InvalidOperationException("Failed to complete a grid.");
        return grid;
    }

    private bool Fill(int[] grid)
    {
        var idx = Array.IndexOf(grid, 0);
        if (idx < 0) return true;
        var digits = Enumerable.Range(1, 9).ToArray();
        Shuffle(digits);
        foreach (var d in digits)
        {
            if (!CanPlace(grid, idx, d)) continue;
            grid[idx] = d;
            if (Fill(grid)) return true;
            grid[idx] = 0;
        }
        return false;
    }

    private static bool CanPlace(int[] grid, int idx, int d)
    {
        int r = idx / 9, c = idx % 9;
        for (var i = 0; i < 9; i++)
        {
            if (grid[r * 9 + i] == d || grid[i * 9 + c] == d) return false;
        }
        int br = r / 3 * 3, bc = c / 3 * 3;
        for (var i = 0; i < 3; i++)
            for (var j = 0; j < 3; j++)
                if (grid[(br + i) * 9 + bc + j] == d) return false;
        return true;
    }

    private int[] RemoveCells(int[] solution, int targetGiven)
    {
        var puzzle = (int[])solution.Clone();
        var order = Enumerable.Range(0, 81).ToArray();
        Shuffle(order);
        var given = 81;
        foreach (var pos in order)
        {
            if (given <= targetGiven) break;
            var backup = puzzle[pos];
            puzzle[pos] = 0;
            if (SudokuSolver.CountSolutions(puzzle, 2) == 1) given--;
            else puzzle[pos] = backup;
        }
        return puzzle;
    }

    private void Shuffle<T>(T[] array)
    {
        for (var i = array.Length - 1; i > 0; i--)
        {
            var j = _random.Next(i + 1);
            (array[i], array[j]) = (array[j], array[i]);
        }
    }

    private static string ToString(int[] grid) => string.Create(81, grid, (span, g) =>
    {
        for (var i = 0; i < 81; i++) span[i] = (char)('0' + g[i]);
    });
}
