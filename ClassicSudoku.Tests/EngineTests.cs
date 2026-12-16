using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Logic;
using Xunit;
using static ClassicSudoku.Tests.TestPuzzles;

namespace ClassicSudoku.Tests;

public class ValidatorAndSolverTests
{
    private readonly SudokuValidator _v = new();

    [Fact]
    public void Known_puzzle_is_solved_to_the_known_solution()
        => Assert.Equal(SudokuSolver.ToFlat(Solution), SudokuSolver.Solve(SudokuSolver.ToFlat(Puzzle)));

    [Fact]
    public void Solved_board_is_recognised_and_broken_board_is_not()
    {
        var grid = GeneratorTests.To2D(SudokuSolver.ToFlat(Solution));
        Assert.True(_v.IsBoardSolved(grid));
        grid[0, 0] = grid[0, 1];
        Assert.False(_v.IsBoardSolved(grid));
    }

    [Fact]
    public void Incomplete_board_is_not_solved()
        => Assert.False(_v.IsBoardSolved(GeneratorTests.To2D(SudokuSolver.ToFlat(Puzzle))));

    [Fact]
    public void Conflicting_givens_are_inconsistent_and_have_no_solutions()
    {
        var grid = SudokuSolver.ToFlat(Puzzle);
        grid[1] = 2; // 2 already at index 0 in the same row
        Assert.False(SudokuSolver.IsConsistent(grid));
        Assert.Equal(0, SudokuSolver.CountSolutions(grid));
        Assert.Null(SudokuSolver.Solve(grid));
    }

    [Fact]
    public void Empty_board_has_many_solutions_and_is_not_unique()
    {
        var empty = new int[81];
        Assert.Equal(2, SudokuSolver.CountSolutions(empty, 2));
        Assert.False(_v.HasUniqueSolution(new int[9, 9]));
    }

    [Fact]
    public void Removing_a_clue_from_a_minimal_ambiguity_gives_multiple_solutions()
    {
        // Wipe an entire row of the solved grid: rows of 9 blanks cannot be unique with the same columns? build ambiguity directly:
        var grid = SudokuSolver.ToFlat(Solution);
        // remove a deadly rectangle: two rows/cols/boxes pattern (swap-able digits)
        // cells (0,0)=2,(0,1)=9 ... find any pair of digits that can swap: clear all occurrences of two digits.
        for (var i = 0; i < 81; i++) if (grid[i] is 1 or 2) grid[i] = 0;
        Assert.True(SudokuSolver.CountSolutions(grid, 2) >= 2);
        Assert.False(_v.HasUniqueSolution(GeneratorTests.To2D(grid)));
    }

    [Fact]
    public void Unsolvable_but_consistent_board_has_zero_solutions()
    {
        // 1..8 across row 0 forces a 9 in (0,8), but column 8 already holds a 9.
        var grid = new int[81];
        for (var c = 0; c < 8; c++) grid[c] = c + 1;
        grid[9 + 8] = 9;
        Assert.True(SudokuSolver.IsConsistent(grid));
        Assert.Equal(0, SudokuSolver.CountSolutions(grid));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(9, 0, 1)]
    [InlineData(-1, 0, 1)]
    [InlineData(0, 9, 1)]
    public void Placement_rejects_out_of_range_input(int row, int col, int value)
        => Assert.False(_v.IsValidPlacement(new int[9, 9], row, col, value));

    [Fact]
    public void Placement_detects_row_column_and_box_conflicts()
    {
        var b = new int[9, 9];
        b[0, 0] = 5;
        Assert.False(_v.IsValidPlacement(b, 0, 8, 5)); // row
        Assert.False(_v.IsValidPlacement(b, 8, 0, 5)); // column
        Assert.False(_v.IsValidPlacement(b, 2, 2, 5)); // box
        Assert.True(_v.IsValidPlacement(b, 4, 4, 5));
    }

    [Fact]
    public void Conflicting_cells_are_reported()
    {
        var b = new int[9, 9];
        b[0, 0] = 5; b[0, 5] = 5; b[5, 0] = 5;
        Assert.Equal(2, _v.GetConflictingCells(b, 0, 0).Count);
        Assert.Empty(_v.GetConflictingCells(b, 4, 4)); // empty cell
    }

    [Fact]
    public void Board_parsing_rejects_bad_lengths_and_characters()
    {
        Assert.Throws<ArgumentException>(() => SudokuSolver.ToFlat("123"));
        Assert.Throws<ArgumentException>(() => SudokuSolver.ToFlat(new string('x', 81)));
    }

    [Fact]
    public void Rating_flags_singles_only_puzzles()
    {
        Assert.True(SudokuSolver.Rate(SudokuSolver.ToFlat(Puzzle)).SolvableBySingles);
        Assert.False(SudokuSolver.Rate(new int[81]).SolvableBySingles);
    }
}

public class EngineInputTests
{
    [Fact]
    public void Correct_entry_scores_and_does_not_count_a_mistake()
    {
        var e = NewEngine();
        var (r, c, right, _) = EmptyCell();
        e.SelectCell(r, c);
        Assert.Equal(MoveOutcome.Correct, e.EnterNumber(right));
        Assert.Equal(0, e.Session.MistakeCount);
        Assert.Equal(GameConstants.ScorePerCorrectCellByDifficulty[Difficulty.Beginner], e.Session.Score);
    }

    [Fact]
    public void Wrong_entry_counts_a_mistake_and_marks_the_cell()
    {
        var e = NewEngine();
        var (r, c, _, wrong) = EmptyCell();
        e.SelectCell(r, c);
        Assert.Equal(MoveOutcome.Mistake, e.EnterNumber(wrong));
        Assert.Equal(1, e.Session.MistakeCount);
        Assert.Equal(CellState.Error, e.Session.Board.GetCell(r, c).State);
        Assert.Equal(0, e.Session.Score);
    }

    [Fact]
    public void Re_entering_the_same_wrong_digit_is_not_counted_twice()
    {
        var e = NewEngine();
        var (r, c, _, wrong) = EmptyCell();
        e.SelectCell(r, c);
        e.EnterNumber(wrong);
        Assert.Equal(MoveOutcome.Ignored, e.EnterNumber(wrong));
        Assert.Equal(1, e.Session.MistakeCount);
    }

    [Fact]
    public void Three_mistakes_lose_the_game_and_freeze_input()
    {
        var e = NewEngine();
        bool? finished = null;
        e.Finished += (_, won) => finished = won;
        for (var i = 0; i < 3; i++)
        {
            var (r, c, _, wrong) = EmptyCell(i);
            e.SelectCell(r, c);
            e.EnterNumber(wrong);
        }
        Assert.Equal(GameStatus.Lost, e.Session.Status);
        Assert.False(finished);
        var (r2, c2, right, _) = EmptyCell(5);
        e.SelectCell(r2, c2);
        Assert.Equal(MoveOutcome.Ignored, e.EnterNumber(right));
    }

    [Fact]
    public void Given_cells_cannot_be_changed()
    {
        var e = NewEngine();
        e.SelectCell(0, 0); // given '2'
        Assert.Equal(MoveOutcome.Ignored, e.EnterNumber(5));
        Assert.Equal(MoveOutcome.Ignored, e.EraseCell());
        Assert.Equal(MoveOutcome.Ignored, e.ToggleNote(5));
        Assert.Equal(0, e.Session.MistakeCount);
    }

    [Fact]
    public void Correct_entries_are_locked_so_they_cannot_be_overwritten_for_a_mistake()
    {
        var e = NewEngine();
        var (r, c, right, wrong) = EmptyCell();
        e.SelectCell(r, c);
        e.EnterNumber(right);
        Assert.Equal(MoveOutcome.Ignored, e.EnterNumber(wrong));
        Assert.Equal(MoveOutcome.Ignored, e.EraseCell());
        Assert.Equal(0, e.Session.MistakeCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(-3)]
    public void Out_of_range_digits_are_rejected(int digit)
    {
        var e = NewEngine();
        var (r, c, _, _) = EmptyCell();
        e.SelectCell(r, c);
        Assert.Equal(MoveOutcome.Ignored, e.EnterNumber(digit));
        Assert.Equal(MoveOutcome.Ignored, e.ToggleNote(digit));
    }

    [Fact]
    public void Input_without_a_selection_or_when_paused_is_ignored()
    {
        var e = NewEngine();
        Assert.Equal(MoveOutcome.Ignored, e.EnterNumber(1));
        var (r, c, right, _) = EmptyCell();
        e.SelectCell(r, c);
        e.Pause();
        Assert.Equal(MoveOutcome.Ignored, e.EnterNumber(right));
    }

    [Fact]
    public void Filling_every_cell_correctly_wins()
    {
        var e = NewEngine();
        bool? won = null;
        e.Finished += (_, w) => won = w;
        for (var i = 0; i < 81; i++)
        {
            if (Puzzle[i] != '0') continue;
            e.SelectCell(i / 9, i % 9);
            e.EnterNumber(Solution[i] - '0');
        }
        Assert.Equal(GameStatus.Won, e.Session.Status);
        Assert.True(won);
        Assert.Equal(0, e.Session.MistakeCount);
    }

    [Fact]
    public void Notes_toggle_on_and_off_and_are_cleared_by_a_number()
    {
        var e = NewEngine();
        var (r, c, right, _) = EmptyCell();
        e.SelectCell(r, c);
        e.ToggleNote(3); e.ToggleNote(4);
        Assert.Equal(new[] { 3, 4 }, e.Session.Board.GetCell(r, c).Notes.OrderBy(x => x));
        e.ToggleNote(3);
        Assert.Equal(new[] { 4 }, e.Session.Board.GetCell(r, c).Notes);
        e.EnterNumber(right);
        Assert.Empty(e.Session.Board.GetCell(r, c).Notes);
    }

    [Fact]
    public void Notes_do_not_cost_mistakes_and_are_blocked_on_a_correct_value()
    {
        var e = NewEngine();
        var (r, c, right, _) = EmptyCell();
        e.SelectCell(r, c);
        e.EnterNumber(right);
        Assert.Equal(MoveOutcome.Ignored, e.ToggleNote(1));
        Assert.Equal(0, e.Session.MistakeCount);
    }

    [Fact]
    public void A_wrong_value_can_be_turned_into_notes()
    {
        var e = NewEngine();
        var (r, c, _, wrong) = EmptyCell();
        e.SelectCell(r, c);
        e.EnterNumber(wrong);
        Assert.Equal(MoveOutcome.NotesChanged, e.ToggleNote(2));
        Assert.Equal(0, e.Session.Board.GetCell(r, c).Value);
        Assert.Equal(1, e.Session.MistakeCount); // mistake stays counted
    }
}

public class UndoRedoTests
{
    [Fact]
    public void Undo_restores_value_and_notes_but_does_not_refund_the_mistake()
    {
        var e = NewEngine();
        var (r, c, _, wrong) = EmptyCell();
        e.SelectCell(r, c);
        e.ToggleNote(7);
        e.EnterNumber(wrong);
        Assert.True(e.Undo());
        var cell = e.Session.Board.GetCell(r, c);
        Assert.Equal(0, cell.Value);
        Assert.Equal(new[] { 7 }, cell.Notes);
        Assert.Equal(1, e.Session.MistakeCount);
    }

    [Fact]
    public void Redo_reapplies_the_undone_move_and_a_new_move_clears_redo()
    {
        var e = NewEngine();
        var (r, c, right, wrong) = EmptyCell();
        e.SelectCell(r, c);
        e.EnterNumber(wrong);
        e.Undo();
        Assert.True(e.Session.CanRedo);
        Assert.True(e.Redo());
        Assert.Equal(wrong, e.Session.Board.GetCell(r, c).Value);
        e.Undo();
        e.EnterNumber(right);
        Assert.False(e.Session.CanRedo);
        Assert.False(e.Redo());
    }

    [Fact]
    public void Undo_and_redo_on_empty_history_return_false()
    {
        var e = NewEngine();
        Assert.False(e.Undo());
        Assert.False(e.Redo());
        Assert.False(e.Session.CanUndo);
    }

    [Fact]
    public void Undo_walks_back_through_several_moves_in_order()
    {
        var e = NewEngine();
        var a = EmptyCell(0); var b = EmptyCell(1);
        e.SelectCell(a.Row, a.Col); e.EnterNumber(a.Right);
        e.SelectCell(b.Row, b.Col); e.EnterNumber(b.Right);
        e.Undo();
        Assert.Equal(0, e.Session.Board.GetCell(b.Row, b.Col).Value);
        Assert.Equal(a.Right, e.Session.Board.GetCell(a.Row, a.Col).Value);
        e.Undo();
        Assert.Equal(0, e.Session.Board.GetCell(a.Row, a.Col).Value);
    }

    [Fact]
    public void Erase_can_be_undone()
    {
        var e = NewEngine();
        var (r, c, _, wrong) = EmptyCell();
        e.SelectCell(r, c);
        e.EnterNumber(wrong);
        e.EraseCell();
        Assert.Equal(0, e.Session.Board.GetCell(r, c).Value);
        e.Undo();
        Assert.Equal(wrong, e.Session.Board.GetCell(r, c).Value);
    }
}

public class TimerAndScoringTests
{
    [Fact]
    public void Timer_counts_only_while_in_progress()
    {
        var e = NewEngine();
        e.Tick(TimeSpan.FromSeconds(5));
        e.Pause();
        e.Tick(TimeSpan.FromSeconds(60));     // app in background / paused
        Assert.Equal(TimeSpan.FromSeconds(5), e.Session.Elapsed);
        e.Resume();
        e.Tick(TimeSpan.FromSeconds(2));
        Assert.Equal(TimeSpan.FromSeconds(7), e.Session.Elapsed);
    }

    [Fact]
    public void Timer_ignores_negative_and_stops_after_the_game_ends()
    {
        var e = NewEngine();
        e.Tick(TimeSpan.FromSeconds(-5));
        Assert.Equal(TimeSpan.Zero, e.Session.Elapsed);
        for (var i = 0; i < 3; i++) { var x = EmptyCell(i); e.SelectCell(x.Row, x.Col); e.EnterNumber(x.Wrong); }
        e.Tick(TimeSpan.FromSeconds(10));
        Assert.Equal(TimeSpan.Zero, e.Session.Elapsed);
    }

    [Theory]
    [InlineData(Difficulty.Beginner, 3, 150)]
    [InlineData(Difficulty.Extreme, 2, 360)]
    [InlineData(Difficulty.Hard, 0, 0)]
    public void Score_is_correct_cells_times_difficulty_weight(Difficulty d, int cells, int expected)
        => Assert.Equal(expected, ScoreCalculator.Calculate(d, cells));

    [Fact]
    public void Hint_revealed_cells_earn_no_score()
    {
        var e = NewEngine();
        e.ApplyHint();
        Assert.Equal(0, e.Session.Score);
        Assert.Equal(1, e.Session.HintsUsed);
    }

    [Fact]
    public void Mistakes_do_not_reduce_the_score_of_correct_cells()
    {
        var e = NewEngine();
        var a = EmptyCell(0); var b = EmptyCell(1);
        e.SelectCell(a.Row, a.Col); e.EnterNumber(a.Right);
        e.SelectCell(b.Row, b.Col); e.EnterNumber(b.Wrong);
        Assert.Equal(50, e.Session.Score);
    }
}

public class SnapshotTests
{
    [Fact]
    public void Save_and_restore_keeps_everything_and_comes_back_paused()
    {
        var e = NewEngine();
        var a = EmptyCell(0); var b = EmptyCell(1); var c = EmptyCell(2);
        e.SelectCell(a.Row, a.Col); e.EnterNumber(a.Right);
        e.SelectCell(b.Row, b.Col); e.EnterNumber(b.Wrong);
        e.SelectCell(c.Row, c.Col); e.ToggleNote(4); e.ToggleNote(6);
        e.Undo();
        e.Tick(TimeSpan.FromSeconds(42));
        e.IsNotesMode = true;

        var json = System.Text.Json.JsonSerializer.Serialize(e.CreateSnapshot());
        var restored = GameEngine.Restore(System.Text.Json.JsonSerializer.Deserialize<GameSnapshot>(json)!);

        Assert.Equal(GameStatus.Paused, restored.Session.Status);
        Assert.Equal(TimeSpan.FromSeconds(42), restored.Session.Elapsed);
        Assert.Equal(e.Session.MistakeCount, restored.Session.MistakeCount);
        Assert.Equal(e.Session.Score, restored.Session.Score);
        Assert.Equal(e.Session.Board.ToBoardString(), restored.Session.Board.ToBoardString());
        Assert.Equal(e.Session.MoveHistory.Count, restored.Session.MoveHistory.Count);
        Assert.Equal(e.Session.RedoHistory.Count, restored.Session.RedoHistory.Count);
        Assert.True(restored.IsNotesMode);
        Assert.Equal(e.Session.Board.GetCell(a.Row, a.Col).Value, restored.Session.Board.GetCell(a.Row, a.Col).Value);

        // the restored game is playable: resume, then redo works
        restored.Resume();
        Assert.True(restored.Undo());
        Assert.True(restored.Redo());
    }

    [Fact]
    public void Timer_does_not_advance_on_a_restored_game_until_resumed()
    {
        var e = NewEngine();
        e.Tick(TimeSpan.FromSeconds(10));
        var restored = GameEngine.Restore(e.CreateSnapshot());
        restored.Tick(TimeSpan.FromSeconds(300));
        Assert.Equal(TimeSpan.FromSeconds(10), restored.Session.Elapsed);
    }

    [Fact]
    public void Corrupt_snapshot_is_rejected()
    {
        var s = NewEngine().CreateSnapshot();
        s.Values = "123";
        Assert.Throws<ArgumentException>(() => GameEngine.Restore(s));
    }
}
