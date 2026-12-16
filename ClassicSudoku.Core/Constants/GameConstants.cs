using ClassicSudoku.Core.Enums;

namespace ClassicSudoku.Core.Constants;

public static class GameConstants
{
    public const int GridSize = 9;
    public const int BoxSize = 3;
    public const int MaxMistakes = 3;

    /// <summary>Maximum number of hints (each one unlocked by a rewarded ad) in a single game.</summary>
    public const int MaxHintsPerGame = 5;

    /// <summary>Upper bound of hints a player can have banked (earned but not yet used).</summary>
    public const int MaxBankedHints = 5;

    public const int MinNumber = 1;
    public const int MaxNumber = 9;

    /// <summary>
    /// Inclusive range of given cells (clues) per difficulty. Ranges never overlap and strictly decrease
    /// with difficulty, so the clue count is a measurable difference between levels.
    /// </summary>
    public static readonly IReadOnlyDictionary<Difficulty, (int Min, int Max)> GivenCellRangeByDifficulty =
        new Dictionary<Difficulty, (int Min, int Max)>
        {
            [Difficulty.Beginner] = (46, 50),
            [Difficulty.Easy] = (38, 45),
            [Difficulty.Medium] = (32, 37),
            [Difficulty.Hard] = (28, 31),
            [Difficulty.Expert] = (25, 27),
            [Difficulty.Extreme] = (22, 24)
        };

    /// <summary>Beginner..Medium puzzles must be fully solvable with naked + hidden singles only.</summary>
    public static bool RequiresSinglesOnly(Difficulty difficulty) => difficulty <= Difficulty.Medium;

    /// <summary>Hard..Extreme puzzles must need more than singles (so they are measurably harder).</summary>
    public static bool RequiresAdvancedTechnique(Difficulty difficulty) => difficulty >= Difficulty.Hard;

    public static readonly IReadOnlyDictionary<Difficulty, int> BaseScoreByDifficulty =
        new Dictionary<Difficulty, int>
        {
            [Difficulty.Beginner] = 20000,
            [Difficulty.Easy] = 30000,
            [Difficulty.Medium] = 40000,
            [Difficulty.Hard] = 50000,
            [Difficulty.Expert] = 60000,
            [Difficulty.Extreme] = 70000
        };

    public static readonly IReadOnlyDictionary<Difficulty, int> ScorePerCorrectCellByDifficulty =
        new Dictionary<Difficulty, int>
        {
            [Difficulty.Beginner] = 50,
            [Difficulty.Easy] = 70,
            [Difficulty.Medium] = 90,
            [Difficulty.Hard] = 120,
            [Difficulty.Expert] = 150,
            [Difficulty.Extreme] = 180
        };
}
