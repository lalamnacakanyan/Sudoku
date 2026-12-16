using ClassicSudoku.Core.Enums;

namespace ClassicSudoku.Core.Models;

public class PlayerStats
{
    public Difficulty Difficulty { get; set; }
    public int GamesWon { get; set; }
    public int GamesPlayed { get; set; }
    public int PerfectWins { get; set; }
    public int BestWinStreak { get; set; }
    public int CurrentStreak { get; set; }
    public int BestTimeSeconds { get; set; }
    public int BestScore { get; set; }
    public double BestScorePercent { get; set; }
    public double AverageTimeSeconds { get; set; }
    public int TotalPlayTimeSeconds { get; set; }

    public double WinRate => GamesPlayed > 0 ? (double)GamesWon / GamesPlayed * 100 : 0;
    public string BestTimeFormatted => TimeSpan.FromSeconds(BestTimeSeconds).ToString(@"mm\:ss");

    // Backward-compatible aliases for existing bindings.
    public int GamesCompleted => GamesWon;
    public int PerfectGames => PerfectWins;
}
