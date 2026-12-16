using ClassicSudoku.Core.Enums;

namespace ClassicSudoku.Core.Logic;

/// <summary>Serializable image of a game in progress (System.Text.Json friendly).</summary>
public sealed class GameSnapshot
{
    public int Version { get; set; } = 1;
    public Difficulty Difficulty { get; set; }
    public string Puzzle { get; set; } = "";
    public string Solution { get; set; } = "";
    public int? PuzzleId { get; set; }
    public Guid SessionId { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public double ElapsedSeconds { get; set; }
    public int Mistakes { get; set; }
    public int HintsUsed { get; set; }
    public bool NotesMode { get; set; }
    public int SelectedIndex { get; set; } = -1;
    /// <summary>81 digits, current value of every cell.</summary>
    public string Values { get; set; } = "";
    /// <summary>81 entries, pencil marks as bitmask (bit n = digit n).</summary>
    public int[] Notes { get; set; } = Array.Empty<int>();
    /// <summary>81 chars, '1' where the value came from a hint.</summary>
    public string HintCells { get; set; } = "";
    public List<SnapshotMove> Undo { get; set; } = new();   // oldest first
    public List<SnapshotMove> Redo { get; set; } = new();   // oldest first
    public List<Guid> AppliedHintRewards { get; set; } = new();
}

public sealed class SnapshotMove
{
    public int Row { get; set; }
    public int Col { get; set; }
    public int PreviousValue { get; set; }
    public int NewValue { get; set; }
    public int[] PreviousNotes { get; set; } = Array.Empty<int>();
    public int[] NewNotes { get; set; } = Array.Empty<int>();
    public bool CausedMistake { get; set; }
}
