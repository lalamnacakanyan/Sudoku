using ClassicSudoku.Core.Enums;

namespace ClassicSudoku.Core.Constants;

public static class GameConstants
{
    public const int GridSize = 9;
    public const int BoxSize = 3;
    public const int MaxMistakes = 3;
    public const int MaxHints = 300;
    public const int MinNumber = 1;
    public const int MaxNumber = 9;

    public static readonly IReadOnlyDictionary<Difficulty, int> GivenCellsByDifficulty =
        new Dictionary<Difficulty, int>
        {
            [Difficulty.Beginner] = 45,
            [Difficulty.Easy] = 40,
            [Difficulty.Medium] = 34,
            [Difficulty.Hard] = 30,
            [Difficulty.Expert] = 26,
            [Difficulty.Extreme] = 24
        };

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
