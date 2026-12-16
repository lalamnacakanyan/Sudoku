using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;

namespace ClassicSudoku.Core.Logic;

public static class ScoreCalculator
{
    /// <summary>Points per correctly filled, player-entered cell. Hint-revealed cells earn nothing.</summary>
    public static int Calculate(Difficulty difficulty, int correctPlayerCells)
        => Math.Max(0, correctPlayerCells) * GameConstants.ScorePerCorrectCellByDifficulty[difficulty];

    public static int Calculate(SudokuBoard board, Difficulty difficulty)
    {
        var correct = 0;
        for (var r = 0; r < 9; r++)
            for (var c = 0; c < 9; c++)
            {
                var cell = board.GetCell(r, c);
                if (cell.IsGiven || cell.IsHintFilled || cell.Value == 0) continue;
                if (cell.Value == board.SolutionString[r * 9 + c] - '0') correct++;
            }
        return Calculate(difficulty, correct);
    }
}
