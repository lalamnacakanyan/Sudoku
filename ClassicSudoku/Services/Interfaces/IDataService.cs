using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;

namespace ClassicSudoku.Services.Interfaces;

public interface IDataService
{
    Task<PuzzleRecord?> GetPuzzleAsync(Difficulty difficulty);
    Task SavePuzzleAsync(PuzzleRecord puzzle);

    Task SaveGameResultAsync(GameResult result);
    Task<List<GameResult>> GetGameResultsAsync(Difficulty? difficulty = null);

    Task<PlayerStats> GetStatsAsync(Difficulty difficulty);

    Task<string?> GetSettingAsync(string key);
    Task SaveSettingAsync(string key, string value);
}
