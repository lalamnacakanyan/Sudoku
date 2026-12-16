using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;

namespace ClassicSudoku.Core.Logic;

public enum MoveOutcome { Ignored, Correct, Mistake, NotesChanged, Erased }

/// <summary>
/// All game rules with no UI/MAUI dependency: input validation, mistakes, notes, undo/redo,
/// hints, scoring, win/lose and the (externally driven) timer. Save/restore via <see cref="GameSnapshot"/>.
/// </summary>
public sealed class GameEngine
{
    private readonly SudokuValidator _validator;
    private readonly Random _random;

    public GameSession Session { get; }
    public SudokuCell? SelectedCell { get; private set; }
    public bool IsNotesMode { get; set; }

    /// <summary>Raised once when the game ends. Argument: true = won, false = lost.</summary>
    public event EventHandler<bool>? Finished;
    /// <summary>Raised after any change a persistence layer should save.</summary>
    public event EventHandler? StateChanged;

    public GameEngine(GameSession session, SudokuValidator? validator = null, Random? random = null)
    {
        Session = session;
        _validator = validator ?? new SudokuValidator();
        _random = random ?? Random.Shared;
        RecalculateScore();
        RefreshUndoRedo();
    }

    public static GameEngine Create(Difficulty difficulty, string puzzle, string solution, int? puzzleId = null,
        SudokuValidator? validator = null, Random? random = null)
        => new(new GameSession(new SudokuBoard(puzzle, solution), difficulty) { PuzzleId = puzzleId }, validator, random);

    // ── timer / lifecycle ────────────────────────────────────────────────────

    /// <summary>Advances the clock. Only counts while the game is InProgress (not paused, won or lost).</summary>
    public void Tick(TimeSpan delta)
    {
        if (Session.Status != GameStatus.InProgress || delta <= TimeSpan.Zero) return;
        Session.Elapsed += delta;
    }

    public void Pause()
    {
        if (Session.Status != GameStatus.InProgress) return;
        Session.Status = GameStatus.Paused;
        RaiseChanged();
    }

    public void Resume()
    {
        if (Session.Status != GameStatus.Paused) return;
        Session.Status = GameStatus.InProgress;
        RaiseChanged();
    }

    // ── selection ────────────────────────────────────────────────────────────

    public void SelectCell(int row, int col)
    {
        if (row is < 0 or > 8 || col is < 0 or > 8) return;
        var cell = Session.Board.GetCell(row, col);
        if (SelectedCell is not null) SelectedCell.IsSelected = false;
        SelectedCell = cell;
        cell.IsSelected = true;
        RefreshHighlights();
    }

    // ── input ────────────────────────────────────────────────────────────────

    private bool CanEdit(SudokuCell? cell) =>
        cell is not null && Session.Status == GameStatus.InProgress && !cell.IsGiven && !IsCorrect(cell);

    private bool IsCorrect(SudokuCell cell) => cell.Value != 0 && cell.Value == Solution(cell);

    private int Solution(SudokuCell cell) => Session.Board.SolutionString[cell.Row * 9 + cell.Col] - '0';

    public MoveOutcome EnterNumber(int number)
    {
        if (number is < GameConstants.MinNumber or > GameConstants.MaxNumber) return MoveOutcome.Ignored;
        var cell = SelectedCell;
        if (!CanEdit(cell) || cell!.Value == number) return MoveOutcome.Ignored;

        var prevValue = cell.Value;
        var prevNotes = NotesOf(cell);
        var correct = number == Solution(cell);

        cell.Notes = new HashSet<int>();
        cell.Value = number;
        cell.State = correct ? CellState.UserInput : CellState.Error;
        if (!correct) Session.MistakeCount++;

        Push(new MoveRecord(cell.Row, cell.Col, prevValue, number, prevNotes, Array.Empty<int>(), !correct));
        RecalculateScore();
        RefreshHighlights();

        if (!correct && Session.MistakeCount >= Session.MistakeLimit)
        {
            End(false);
        }
        else
        {
            CheckWin();
        }

        RaiseChanged();
        return correct ? MoveOutcome.Correct : MoveOutcome.Mistake;
    }

    public MoveOutcome ToggleNote(int number)
    {
        if (number is < GameConstants.MinNumber or > GameConstants.MaxNumber) return MoveOutcome.Ignored;
        var cell = SelectedCell;
        if (cell is null || Session.Status != GameStatus.InProgress || cell.IsGiven || IsCorrect(cell))
            return MoveOutcome.Ignored;

        var prevValue = cell.Value;
        var prevNotes = NotesOf(cell);

        // A wrong value can be turned into notes without erasing first; any other value blocks notes.
        if (cell.Value != 0)
        {
            if (cell.State != CellState.Error) return MoveOutcome.Ignored;
            cell.Value = 0;
            cell.State = CellState.Empty;
        }

        var notes = new HashSet<int>(cell.Notes);
        if (!notes.Remove(number)) notes.Add(number);
        cell.Notes = notes;

        Push(new MoveRecord(cell.Row, cell.Col, prevValue, 0, prevNotes, NotesOf(cell), false));
        RecalculateScore();
        RefreshHighlights();
        RaiseChanged();
        return MoveOutcome.NotesChanged;
    }

    public MoveOutcome EraseCell()
    {
        var cell = SelectedCell;
        if (!CanEdit(cell) || (cell!.Value == 0 && cell.Notes.Count == 0)) return MoveOutcome.Ignored;

        var move = new MoveRecord(cell.Row, cell.Col, cell.Value, 0, NotesOf(cell), Array.Empty<int>(), false);
        cell.Value = 0;
        cell.State = CellState.Empty;
        cell.Notes = new HashSet<int>();
        Push(move);
        RecalculateScore();
        RefreshHighlights();
        RaiseChanged();
        return MoveOutcome.Erased;
    }

    // ── undo / redo ──────────────────────────────────────────────────────────

    /// <summary>Reverts the last action. Mistakes already counted are NOT refunded.</summary>
    public bool Undo()
    {
        if (Session.Status != GameStatus.InProgress || Session.MoveHistory.Count == 0) return false;
        var move = Session.MoveHistory.Pop();
        Apply(move.Row, move.Col, move.PreviousValue, move.PreviousNotes);
        Session.RedoHistory.Push(move);
        AfterHistoryChange();
        return true;
    }

    public bool Redo()
    {
        if (Session.Status != GameStatus.InProgress || Session.RedoHistory.Count == 0) return false;
        var move = Session.RedoHistory.Pop();
        Apply(move.Row, move.Col, move.NewValue, move.NewNotes);
        Session.MoveHistory.Push(move);
        AfterHistoryChange();
        CheckWin();
        return true;
    }

    private void Apply(int row, int col, int value, int[] notes)
    {
        var cell = Session.Board.GetCell(row, col);
        cell.Value = value;
        cell.Notes = new HashSet<int>(notes);
        cell.IsErrorPulse = false;
        cell.State = value == 0 ? CellState.Empty : value == Solution(cell) ? CellState.UserInput : CellState.Error;
    }

    private void AfterHistoryChange()
    {
        RefreshUndoRedo();
        RecalculateScore();
        RefreshHighlights();
        RaiseChanged();
    }

    // ── hints ────────────────────────────────────────────────────────────────

    public bool HintLimitReached => Session.HintsUsed >= GameConstants.MaxHintsPerGame;

    public bool CanReceiveHint =>
        Session.Status is GameStatus.InProgress or GameStatus.Paused && !HintLimitReached && FindHintTarget() is not null;

    /// <summary>
    /// Reveals one correct cell (the selected cell if it is unsolved, otherwise a random unsolved one).
    /// <paramref name="rewardId"/> makes the call idempotent: a reward id can fill at most one cell.
    /// Returns the cell, or null when nothing was applied.
    /// </summary>
    public (int Row, int Col)? ApplyHint(Guid? rewardId = null)
    {
        if (Session.Status is not (GameStatus.InProgress or GameStatus.Paused) || HintLimitReached) return null;
        if (rewardId is { } id && Session.AppliedHintRewards.Contains(id)) return null;

        var cell = FindHintTarget();
        if (cell is null) return null;

        cell.Notes = new HashSet<int>();
        cell.Value = Solution(cell);
        cell.State = CellState.UserInput;
        cell.IsHintFilled = true;
        Session.HintsUsed++;
        if (rewardId is { } rid) Session.AppliedHintRewards.Add(rid);

        // Earlier moves on this cell no longer make sense once it is revealed.
        DropHistoryFor(cell.Row, cell.Col);
        SelectCell(cell.Row, cell.Col);
        RecalculateScore();
        CheckWin();
        RaiseChanged();
        return (cell.Row, cell.Col);
    }

    private SudokuCell? FindHintTarget()
    {
        if (SelectedCell is { IsGiven: false } sel && !IsCorrect(sel)) return sel;
        var candidates = Session.Board.Cells.Cast<SudokuCell>().Where(c => !c.IsGiven && !IsCorrect(c)).ToList();
        return candidates.Count == 0 ? null : candidates[_random.Next(candidates.Count)];
    }

    private void DropHistoryFor(int row, int col)
    {
        var undo = Session.MoveHistory.Reverse().Where(m => m.Row != row || m.Col != col).ToList();
        var redo = Session.RedoHistory.Reverse().Where(m => m.Row != row || m.Col != col).ToList();
        Session.MoveHistory.Clear(); Session.RedoHistory.Clear();
        foreach (var m in undo) Session.MoveHistory.Push(m);
        foreach (var m in redo) Session.RedoHistory.Push(m);
        RefreshUndoRedo();
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private static int[] NotesOf(SudokuCell cell) => cell.Notes.OrderBy(n => n).ToArray();

    private void Push(MoveRecord move)
    {
        Session.MoveHistory.Push(move);
        Session.RedoHistory.Clear();
        RefreshUndoRedo();
    }

    private void RefreshUndoRedo()
    {
        Session.CanUndo = Session.MoveHistory.Count > 0;
        Session.CanRedo = Session.RedoHistory.Count > 0;
    }

    private void RecalculateScore() => Session.Score = ScoreCalculator.Calculate(Session.Board, Session.Difficulty);

    private void CheckWin()
    {
        if (Session.Status != GameStatus.InProgress || Session.Board.EmptyCellCount != 0) return;
        var grid = new int[9, 9];
        for (var r = 0; r < 9; r++)
            for (var c = 0; c < 9; c++)
                grid[r, c] = Session.Board.GetCell(r, c).Value;
        if (_validator.IsBoardSolved(grid)) End(true);
    }

    private void End(bool won)
    {
        Session.Status = won ? GameStatus.Won : GameStatus.Lost;
        Finished?.Invoke(this, won);
    }

    private void RaiseChanged() => StateChanged?.Invoke(this, EventArgs.Empty);

    private void RefreshHighlights()
    {
        var board = Session.Board;
        var sel = SelectedCell;
        HashSet<SudokuCell>? peers = sel is null ? null : board.GetPeerCells(sel.Row, sel.Col).ToHashSet();
        foreach (var cell in board.Cells)
        {
            if (cell.IsSelected) continue;
            if (cell.State == CellState.Error) continue; // keep error highlight when selection moves
            if (sel is not null && cell.Value != 0 && cell.Value == sel.Value) cell.State = CellState.SameNumber;
            else if (peers is not null && peers.Contains(cell)) cell.State = CellState.Highlighted;
            else if (cell.IsGiven) cell.State = CellState.Given;
            else cell.State = cell.Value == 0 ? CellState.Empty : CellState.UserInput;
        }
    }

    // ── snapshot ─────────────────────────────────────────────────────────────

    public GameSnapshot CreateSnapshot()
    {
        var board = Session.Board;
        var values = new char[81];
        var hints = new char[81];
        var notes = new int[81];
        for (var i = 0; i < 81; i++)
        {
            var cell = board.GetCell(i / 9, i % 9);
            values[i] = (char)('0' + cell.Value);
            hints[i] = cell.IsHintFilled ? '1' : '0';
            notes[i] = cell.Notes.Aggregate(0, (m, n) => m | (1 << n));
        }

        return new GameSnapshot
        {
            Difficulty = Session.Difficulty,
            Puzzle = board.PuzzleString,
            Solution = board.SolutionString,
            PuzzleId = Session.PuzzleId,
            SessionId = Session.SessionId,
            StartedAtUtc = Session.StartedAt,
            ElapsedSeconds = Session.Elapsed.TotalSeconds,
            Mistakes = Session.MistakeCount,
            HintsUsed = Session.HintsUsed,
            NotesMode = IsNotesMode,
            SelectedIndex = SelectedCell is null ? -1 : SelectedCell.Row * 9 + SelectedCell.Col,
            Values = new string(values),
            Notes = notes,
            HintCells = new string(hints),
            Undo = Session.MoveHistory.Reverse().Select(ToSnap).ToList(),
            Redo = Session.RedoHistory.Reverse().Select(ToSnap).ToList(),
            AppliedHintRewards = Session.AppliedHintRewards.ToList()
        };
    }

    /// <summary>
    /// Rebuilds a game from a snapshot. A game that was running is restored as Paused so the timer
    /// never keeps counting while the app was away; the player resumes explicitly.
    /// </summary>
    public static GameEngine Restore(GameSnapshot s, SudokuValidator? validator = null, Random? random = null)
    {
        if (s.Values.Length != 81 || s.HintCells.Length != 81 || s.Notes.Length != 81)
            throw new ArgumentException("Corrupt snapshot.", nameof(s));

        var board = new SudokuBoard(s.Puzzle, s.Solution);
        for (var i = 0; i < 81; i++)
        {
            var cell = board.GetCell(i / 9, i % 9);
            if (cell.IsGiven) continue;
            var v = s.Values[i] - '0';
            if (v is < 0 or > 9) throw new ArgumentException("Corrupt snapshot.", nameof(s));
            cell.Value = v;
            cell.IsHintFilled = s.HintCells[i] == '1';
            cell.Notes = Enumerable.Range(1, 9).Where(n => (s.Notes[i] & (1 << n)) != 0).ToHashSet();
            cell.State = v == 0 ? CellState.Empty
                : v == s.Solution[i] - '0' ? CellState.UserInput : CellState.Error;
        }

        var session = new GameSession(board, s.Difficulty)
        {
            SessionId = s.SessionId,
            StartedAt = s.StartedAtUtc,
            PuzzleId = s.PuzzleId,
            Status = GameStatus.Paused,
            MistakeCount = s.Mistakes,
            HintsUsed = s.HintsUsed,
            Elapsed = TimeSpan.FromSeconds(Math.Max(0, s.ElapsedSeconds))
        };
        foreach (var m in s.Undo) session.MoveHistory.Push(FromSnap(m));
        foreach (var m in s.Redo) session.RedoHistory.Push(FromSnap(m));
        foreach (var id in s.AppliedHintRewards) session.AppliedHintRewards.Add(id);

        var engine = new GameEngine(session, validator, random) { IsNotesMode = s.NotesMode };
        if (s.SelectedIndex is >= 0 and < 81) engine.SelectCell(s.SelectedIndex / 9, s.SelectedIndex % 9);
        return engine;
    }

    private static SnapshotMove ToSnap(MoveRecord m) => new()
    {
        Row = m.Row, Col = m.Col, PreviousValue = m.PreviousValue, NewValue = m.NewValue,
        PreviousNotes = m.PreviousNotes, NewNotes = m.NewNotes, CausedMistake = m.CausedMistake
    };

    private static MoveRecord FromSnap(SnapshotMove m) =>
        new(m.Row, m.Col, m.PreviousValue, m.NewValue, m.PreviousNotes, m.NewNotes, m.CausedMistake);
}
