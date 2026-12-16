using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Models;
using ClassicSudoku.Services.Interfaces;

namespace ClassicSudoku.Services.Local;

public class LocalDataService(DatabaseService databaseService, PuzzleBankService puzzleBankService) : IDataService
{
    private sealed class SettingValue
    {
        public string Value { get; set; } = string.Empty;
    }

    public async Task<PuzzleRecord?> GetPuzzleAsync(Difficulty difficulty)
    {
        var db = await databaseService.GetConnectionAsync();
        await puzzleBankService.SeedInitialPuzzlesAsync();

        var puzzle = await db.Table<PuzzleRecord>()
            .Where(p => p.Difficulty == difficulty)
            .OrderBy(p => p.TimesUsed)
            .ThenBy(p => p.Id)
            .FirstOrDefaultAsync();

        if (puzzle is not null)
        {
            puzzle.TimesUsed++;
            await db.UpdateAsync(puzzle);
        }

        return puzzle;
    }

    public async Task SavePuzzleAsync(PuzzleRecord puzzle)
    {
        var db = await databaseService.GetConnectionAsync();
        if (puzzle.Id == 0)
        {
            await db.InsertAsync(puzzle);
        }
        else
        {
            await db.UpdateAsync(puzzle);
        }
    }

    public async Task SaveGameResultAsync(GameResult result)
    {
        var db = await databaseService.GetConnectionAsync();
        if (result.Id == 0)
        {
            await db.InsertAsync(result);
        }
        else
        {
            await db.UpdateAsync(result);
        }
    }

    public async Task<List<GameResult>> GetGameResultsAsync(Difficulty? difficulty = null)
    {
        var db = await databaseService.GetConnectionAsync();
        var query = db.Table<GameResult>();

        if (difficulty.HasValue)
        {
            var key = difficulty.Value.ToString();
            query = query.Where(r => r.Difficulty == key);
        }

        return await query.OrderByDescending(r => r.StartedAt).ToListAsync();
    }

    public async Task<PlayerStats> GetStatsAsync(Difficulty difficulty)
    {
        var results = await GetGameResultsAsync(difficulty);
        var completed = results.Where(r => r.IsCompleted).ToList();
        var bestScore = results.Count == 0 ? 0 : results.Max(r => r.Score);
        var maxPossibleScore = GameConstants.BaseScoreByDifficulty[difficulty];
        var bestScorePercent = maxPossibleScore > 0
            ? Math.Min(100d, (double)bestScore / maxPossibleScore * 100d)
            : 0d;

        return new PlayerStats
        {
            Difficulty = difficulty,
            GamesPlayed = results.Count,
            GamesWon = completed.Count,
            PerfectWins = completed.Count(r => r.IsPerfect),
            BestTimeSeconds = completed.Count == 0 ? 0 : completed.Min(r => r.DurationSeconds),
            BestScore = bestScore,
            BestScorePercent = bestScorePercent,
            AverageTimeSeconds = completed.Count == 0 ? 0 : completed.Average(r => r.DurationSeconds),
            TotalPlayTimeSeconds = results.Sum(r => r.DurationSeconds)
        };
    }

    public async Task<string?> GetSettingAsync(string key)
    {
        var db = await databaseService.GetConnectionAsync();
        var rows = await db.QueryAsync<SettingValue>(
            "SELECT Value FROM AppSettings WHERE Key = ? LIMIT 1",
            key);
        return rows.FirstOrDefault()?.Value;
    }

    public async Task SaveSettingAsync(string key, string value)
    {
        var db = await databaseService.GetConnectionAsync();
        await db.ExecuteAsync(
            "INSERT OR REPLACE INTO AppSettings (Key, Value) VALUES (?, ?)",
            key,
            value);
    }
}
