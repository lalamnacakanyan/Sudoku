namespace ClassicSudoku.Core.Models;

/// <summary>One undoable user action on a single cell (value and/or pencil marks).</summary>
public record MoveRecord(
    int Row,
    int Col,
    int PreviousValue,
    int NewValue,
    int[] PreviousNotes,
    int[] NewNotes,
    bool CausedMistake);
