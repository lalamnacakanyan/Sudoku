using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Models;
using ClassicSudoku.Services.Interfaces;

namespace ClassicSudoku.Services.Local;

public class StatsService(IDataService dataService) : IStatsService
{
    public async Task SaveResultAsync(GameResult result)
    {
        await dataService.SaveGameResultAsync(result);
    }

    public async Task<PlayerStats> GetStatsAsync(Difficulty difficulty)
    {
        var results = await dataService.GetGameResultsAsync(difficulty);
        var won = results.Where(r => r.IsCompleted).ToList();
        var bestScore = results.Count > 0 ? results.Max(r => r.Score) : 0;
        var maxPossibleScore = GameConstants.BaseScoreByDifficulty[difficulty];
        var bestScorePercent = maxPossibleScore > 0
            ? Math.Min(100d, (double)bestScore / maxPossibleScore * 100d)
            : 0d;

        return new PlayerStats
        {
            Difficulty = difficulty,
            GamesPlayed = results.Count,
            GamesWon = won.Count,
            PerfectWins = won.Count(r => r.IsPerfect),
            BestTimeSeconds = won.Count > 0 ? won.Min(r => r.DurationSeconds) : 0,
            BestScore = bestScore,
            BestScorePercent = bestScorePercent,
            AverageTimeSeconds = won.Count > 0 ? won.Average(r => r.DurationSeconds) : 0,
            BestWinStreak = CalculateBestStreak(results),
            CurrentStreak = CalculateCurrentStreak(results),
            TotalPlayTimeSeconds = results.Sum(r => r.DurationSeconds)
        };
    }

    public async Task<TimeSpan?> GetBestTimeAsync(Difficulty difficulty)
    {
        var results = await dataService.GetGameResultsAsync(difficulty);
        var best = results.Where(r => r.IsCompleted).OrderBy(r => r.DurationSeconds).FirstOrDefault();
        return best is null ? null : TimeSpan.FromSeconds(best.DurationSeconds);
    }

    public async Task<List<GameResult>> GetRecentResultsAsync(int count = 20)
    {
        var results = await dataService.GetGameResultsAsync();
        return results.OrderByDescending(r => r.StartedAt).Take(count).ToList();
    }

    private static int CalculateBestStreak(List<GameResult> results)
    {
        var best = 0;
        var current = 0;
        foreach (var result in results.OrderBy(r => r.StartedAt))
        {
            if (result.IsCompleted)
            {
                current++;
                best = Math.Max(best, current);
            }
            else
            {
                current = 0;
            }
        }

        return best;
    }

    private static int CalculateCurrentStreak(List<GameResult> results)
    {
        var streak = 0;
        foreach (var result in results.OrderByDescending(r => r.StartedAt))
        {
            if (result.IsCompleted)
            {
                streak++;
            }
            else
            {
                break;
            }
        }

        return streak;
    }
}
