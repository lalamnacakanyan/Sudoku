namespace ClassicSudoku.Core.Models;

public record MoveRecord(
    int Row,
    int Col,
    int PreviousValue,
    int NewValue,
    HashSet<int> PreviousNotes,
    bool WasError
);
