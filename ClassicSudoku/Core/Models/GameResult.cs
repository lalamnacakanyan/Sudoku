using SQLite;

namespace ClassicSudoku.Core.Models;

[Table("GameResults")]
public class GameResult
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Difficulty { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int DurationSeconds { get; set; }
    public int MistakeCount { get; set; }
    public int HintsUsed { get; set; }
    public int Score { get; set; }
    public bool IsCompleted { get; set; }
    [Ignore]
    public bool IsPerfect => IsCompleted && MistakeCount == 0 && HintsUsed == 0;
    public int? PuzzleId { get; set; }
}
