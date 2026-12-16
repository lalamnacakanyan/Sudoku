using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Logic;
using Xunit;

namespace ClassicSudoku.Tests;

public class GeneratorTests
{
    public static IEnumerable<object[]> Levels => Enum.GetValues<Difficulty>().Select(d => new object[] { d });

    [Theory, MemberData(nameof(Levels))]
    public void Generated_puzzle_has_exactly_one_solution_and_valid_solution(Difficulty d)
    {
        var gen = new SudokuGenerator(new Random(1234 + (int)d));
        for (var i = 0; i < 5; i++)
        {
            var p = gen.Generate(d);
            Assert.Equal(1, SudokuSolver.CountSolutions(SudokuSolver.ToFlat(p.Puzzle), 2));

            var solution = SudokuSolver.ToFlat(p.Solution);
            Assert.True(SudokuSolver.IsConsistent(solution));
            Assert.DoesNotContain(0, solution);
            Assert.True(new SudokuValidator().IsBoardSolved(To2D(solution)));

            // puzzle clues are a subset of the solution
            for (var k = 0; k < 81; k++)
                if (p.Puzzle[k] != '0') Assert.Equal(p.Solution[k], p.Puzzle[k]);

            // and solving the puzzle reproduces the stored solution
            Assert.Equal(solution, SudokuSolver.Solve(SudokuSolver.ToFlat(p.Puzzle)));
        }
    }

    [Theory, MemberData(nameof(Levels))]
    public void Clue_count_is_inside_the_range_for_the_difficulty(Difficulty d)
    {
        var (min, max) = GameConstants.GivenCellRangeByDifficulty[d];
        var gen = new SudokuGenerator(new Random(99 + (int)d));
        for (var i = 0; i < 5; i++)
        {
            var clues = gen.Generate(d).Puzzle.Count(c => c != '0');
            Assert.InRange(clues, min, max);
        }
    }

    [Fact]
    public void Clue_ranges_do_not_overlap_and_decrease_with_difficulty()
    {
        var levels = Enum.GetValues<Difficulty>().OrderBy(d => (int)d).ToArray();
        for (var i = 1; i < levels.Length; i++)
        {
            var easier = GameConstants.GivenCellRangeByDifficulty[levels[i - 1]];
            var harder = GameConstants.GivenCellRangeByDifficulty[levels[i]];
            Assert.True(harder.Max < easier.Min, $"{levels[i]} overlaps {levels[i - 1]}");
        }
    }

    [Theory, MemberData(nameof(Levels))]
    public void Difficulty_technique_rule_holds(Difficulty d)
    {
        var gen = new SudokuGenerator(new Random(7 + (int)d));
        var p = gen.Generate(d);
        if (GameConstants.RequiresSinglesOnly(d)) Assert.True(p.Rating.SolvableBySingles);
        if (GameConstants.RequiresAdvancedTechnique(d)) Assert.False(p.Rating.SolvableBySingles);
    }

    [Fact]
    public void Average_clues_strictly_decrease_across_levels()
    {
        var averages = Enum.GetValues<Difficulty>().OrderBy(d => (int)d).Select(d =>
        {
            var gen = new SudokuGenerator(new Random(500 + (int)d));
            return Enumerable.Range(0, 4).Average(_ => gen.Generate(d).Puzzle.Count(c => c != '0'));
        }).ToArray();
        for (var i = 1; i < averages.Length; i++) Assert.True(averages[i] < averages[i - 1]);
    }

    [Fact]
    public void Two_generations_differ()
    {
        var gen = new SudokuGenerator(new Random(5));
        Assert.NotEqual(gen.Generate(Difficulty.Easy).Puzzle, gen.Generate(Difficulty.Easy).Puzzle);
    }

    [Fact]
    public void Bank_puzzles_are_valid_unique_and_match_difficulty_clue_ranges()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "puzzles_bank.json");
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
        var count = 0;
        var perLevel = new Dictionary<Difficulty, int>();
        foreach (var e in doc.RootElement.GetProperty("puzzles").EnumerateArray())
        {
            var level = Enum.Parse<Difficulty>(e.GetProperty("Difficulty").GetString()!);
            perLevel[level] = perLevel.GetValueOrDefault(level) + 1;
            var puzzle = e.GetProperty("Puzzle").GetString()!;
            var (min, max) = GameConstants.GivenCellRangeByDifficulty[level];
            Assert.InRange(puzzle.Count(c => c != '0'), min, max);
            var solution = e.GetProperty("Solution").GetString()!;
            Assert.Equal(1, SudokuSolver.CountSolutions(SudokuSolver.ToFlat(puzzle), 2));
            Assert.Equal(SudokuSolver.ToFlat(solution), SudokuSolver.Solve(SudokuSolver.ToFlat(puzzle)));
            count++;
        }
        Assert.True(count > 0);
        foreach (var d in Enum.GetValues<Difficulty>()) Assert.True(perLevel.GetValueOrDefault(d) >= 100, $"bank has too few {d} puzzles");
    }

    internal static int[,] To2D(int[] flat)
    {
        var b = new int[9, 9];
        for (var i = 0; i < 81; i++) b[i / 9, i % 9] = flat[i];
        return b;
    }
}
