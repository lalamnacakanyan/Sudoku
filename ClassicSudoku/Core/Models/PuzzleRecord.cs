using ClassicSudoku.Core.Enums;
using SQLite;

namespace ClassicSudoku.Core.Models;

[Table("PuzzleBank")]
public class PuzzleRecord
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public Difficulty Difficulty { get; set; }
    public string Puzzle { get; set; } = string.Empty;
    public string Solution { get; set; } = string.Empty;
    public int TimesUsed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
