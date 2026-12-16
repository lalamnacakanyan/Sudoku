using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;

namespace ClassicSudoku.Services.Interfaces;

public interface IStatsService
{
    Task SaveResultAsync(GameResult result);
    Task<PlayerStats> GetStatsAsync(Difficulty difficulty);
    Task<TimeSpan?> GetBestTimeAsync(Difficulty difficulty);
    Task<List<GameResult>> GetRecentResultsAsync(int count = 20);
}
