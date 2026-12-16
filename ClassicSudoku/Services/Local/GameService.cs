using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;
using ClassicSudoku.Core.Constants;
using ClassicSudoku.Services.Interfaces;
using ClassicSudoku.Services.Validators;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassicSudoku.Services.Local;

public partial class GameService : ObservableObject, IGameService
{
    private readonly IPuzzleService _puzzleService;
    private readonly SudokuValidator _validator;
    private readonly IStatsService _statsService;
    private readonly SemaphoreSlim _warmupLock = new(1, 1);
    private bool _isPrewarmed;

    [ObservableProperty] private GameSession? currentSession;
    [ObservableProperty] private SudokuCell? selectedCell;

    private IDispatcherTimer? _timer;
    private bool _isNotesMode;

    public bool IsNotesMode
    {
        get => _isNotesMode;
        private set => SetProperty(ref _isNotesMode, value);
    }

    public GameService(IPuzzleService puzzleService, SudokuValidator validator, IStatsService statsService)
    {
        _puzzleService = puzzleService;
        _validator = validator;
        _statsService = statsService;
    }

    public async Task<GameSession> StartNewGameAsync(Difficulty difficulty)
    {
        StopTimer();
        CurrentSession = await CreateSessionAsync(difficulty);
        SelectedCell = null;
        IsNotesMode = false;
        StartTimer();
        return CurrentSession;
    }

    public async Task<GameSession> StartGameAsync(Difficulty difficulty) => await StartNewGameAsync(difficulty);

    public async Task PrewarmAsync()
    {
        if (_isPrewarmed)
        {
            return;
        }

        await _warmupLock.WaitAsync();
        try
        {
            if (_isPrewarmed)
            {
                return;
            }

            _ = await CreateSessionAsync(Difficulty.Beginner);
            _isPrewarmed = true;
        }
        finally
        {
            _warmupLock.Release();
        }
    }

    public void PauseGame()
    {
        if (CurrentSession?.Status == GameStatus.InProgress)
        {
            StopTimer();
            CurrentSession.Status = GameStatus.Paused;
        }
    }

    public void ResumeGame()
    {
        if (CurrentSession?.Status == GameStatus.Paused)
        {
            CurrentSession.Status = GameStatus.InProgress;
            StartTimer();
        }
    }

    public void SelectCell(int row, int col)
    {
        if (CurrentSession == null)
        {
            return;
        }

        var cell = CurrentSession.Board.GetCell(row, col);
        if (SelectedCell != null)
        {
            SelectedCell.IsSelected = false;
        }

        SelectedCell = cell;
        cell.IsSelected = true;
        UpdateHighlights(row, col, cell.Value);
    }

    public bool MakeMove(int row, int column, int value)
    {
        if (CurrentSession == null || CurrentSession.Status != GameStatus.InProgress)
        {
            return false;
        }

        SelectCell(row, column);
        if (SelectedCell == null || SelectedCell.IsGiven)
        {
            return false;
        }

        if (value == 0)
        {
            EraseCell();
            return true;
        }

        if (IsNotesMode)
        {
            ToggleNote(value);
        }
        else
        {
            EnterNumber(value);
        }

        return true;
    }

    private void UpdateHighlights(int selectedRow, int selectedCol, int selectedValue)
    {
        var board = CurrentSession!.Board;
        var peers = board.GetPeerCells(selectedRow, selectedCol).ToHashSet();

        foreach (var cell in board.Cells)
        {
            if (cell.IsSelected)
            {
                continue;
            }

            if (cell.State == CellState.Error)
            {
                // Preserve error highlight even when user selects another cell.
            }
            else if (cell.Value != 0 && cell.Value == selectedValue)
            {
                cell.State = CellState.SameNumber;
            }
            else if (peers.Contains(cell))
            {
                cell.State = CellState.Highlighted;
            }
            else if (cell.IsGiven)
            {
                cell.State = CellState.Given;
            }
            else
            {
                cell.State = CellState.Empty;
            }
        }
    }

    public void EnterNumber(int number)
    {
        if (CurrentSession == null || SelectedCell == null)
        {
            return;
        }

        if (SelectedCell.IsGiven || CurrentSession.Status != GameStatus.InProgress)
        {
            return;
        }

        var cell = SelectedCell;
        var session = CurrentSession;
        var board = session.Board;
        var solutionValue = board.SolutionString[cell.Row * 9 + cell.Col] - '0';
        var previousNotes = new HashSet<int>(cell.Notes);

        // Any explicit number input replaces notes on this cell.
        cell.Notes = new HashSet<int>();

        if (number == solutionValue)
        {
            cell.Value = number;
            cell.State = CellState.UserInput;
            UpdateHighlights(cell.Row, cell.Col, number);
            UpdateScoreFromBoard(session);
            CheckWinCondition();
            return;
        }

        // Track only wrong entries for Undo; correct entries remain committed.
        session.MoveHistory.Push(new MoveRecord(
            cell.Row,
            cell.Col,
            cell.Value,
            number,
            previousNotes,
            true));

        cell.Value = number;
        cell.State = CellState.Error;
        _ = PulseErrorBorderAsync(cell);
        session.MistakeCount++;
        UpdateScoreFromBoard(session);
        if (session.MistakeCount >= session.MistakeLimit)
        {
            HandleGameLost();
        }
    }

    public void ToggleNote(int number)
    {
        if (CurrentSession == null || SelectedCell == null)
        {
            return;
        }

        if (SelectedCell.IsGiven)
        {
            return;
        }

        // Allow converting a wrong entered value to notes without forcing erase first.
        if (SelectedCell.Value != 0)
        {
            if (SelectedCell.State != CellState.Error)
            {
                return;
            }

            SelectedCell.Value = 0;
            SelectedCell.State = CellState.Empty;
        }

        CurrentSession.MoveHistory.Push(new MoveRecord(
            SelectedCell.Row,
            SelectedCell.Col,
            SelectedCell.Value,
            SelectedCell.Value,
            new HashSet<int>(SelectedCell.Notes),
            false));

        var updatedNotes = new HashSet<int>(SelectedCell.Notes);
        if (updatedNotes.Contains(number))
        {
            updatedNotes.Remove(number);
        }
        else
        {
            updatedNotes.Add(number);
        }

        SelectedCell.Notes = updatedNotes;
    }

    public void EraseCell()
    {
        if (CurrentSession == null || SelectedCell == null || SelectedCell.IsGiven)
        {
            return;
        }

        var cell = SelectedCell;
        CurrentSession.MoveHistory.Push(new MoveRecord(
            cell.Row,
            cell.Col,
            cell.Value,
            0,
            new HashSet<int>(cell.Notes),
            false));

        cell.Value = 0;
        cell.State = CellState.Empty;
        cell.Notes = new HashSet<int>();
        UpdateScoreFromBoard(CurrentSession);
    }

    public bool Undo()
    {
        if (CurrentSession == null || !CurrentSession.MoveHistory.Any())
        {
            return false;
        }

        var move = CurrentSession.MoveHistory.Pop();
        var cell = CurrentSession.Board.GetCell(move.Row, move.Col);
        cell.Value = move.PreviousValue;
        cell.Notes = move.PreviousNotes;
        cell.IsErrorPulse = false;
        cell.State = move.PreviousValue == 0
            ? CellState.Empty
            : CellState.UserInput;
        UpdateScoreFromBoard(CurrentSession);

        return true;
    }

    public (int row, int col)? GetHint()
    {
        if (CurrentSession == null || CurrentSession.Status != GameStatus.InProgress)
        {
            return null;
        }

        if (CurrentSession.HintsUsed >= GameConstants.MaxHints)
        {
            return null;
        }

        var emptyCells = CurrentSession.Board.Cells.Cast<SudokuCell>()
            .Where(c => !c.IsGiven && c.Value == 0)
            .ToList();
        if (emptyCells.Count == 0)
        {
            return null;
        }

        CurrentSession.HintsUsed++;
        var hintCell = emptyCells[Random.Shared.Next(emptyCells.Count)];
        var solutionValue = CurrentSession.Board.SolutionString[hintCell.Row * 9 + hintCell.Col] - '0';
        hintCell.Value = solutionValue;
        hintCell.State = CellState.UserInput;
        UpdateScoreFromBoard(CurrentSession);

        CheckWinCondition();
        return (hintCell.Row, hintCell.Col);
    }

    public bool Hint() => GetHint().HasValue;

    public void ToggleNotesMode(bool enabled)
    {
        IsNotesMode = enabled;
    }

    private void CheckWinCondition()
    {
        var session = CurrentSession!;
        if (session.Board.EmptyCellCount != 0)
        {
            return;
        }

        var boardArray = BoardTo2DArray(session.Board);
        if (_validator.IsBoardSolved(boardArray))
        {
            StopTimer();
            session.Status = GameStatus.Won;
            _ = SaveResultAsync(session, true);
        }
    }

    private void HandleGameLost()
    {
        StopTimer();
        CurrentSession!.Status = GameStatus.Lost;
        _ = SaveResultAsync(CurrentSession, false);
    }

    private async Task SaveResultAsync(GameSession session, bool won)
    {
        var result = new GameResult
        {
            Difficulty = session.Difficulty.ToString(),
            StartedAt = session.StartedAt,
            CompletedAt = won ? DateTime.UtcNow : null,
            DurationSeconds = (int)session.Elapsed.TotalSeconds,
            MistakeCount = session.MistakeCount,
            HintsUsed = session.HintsUsed,
            Score = session.Score,
            IsCompleted = won,
            PuzzleId = session.PuzzleId
        };

        await _statsService.SaveResultAsync(result);
    }

    private void StartTimer()
    {
        _timer?.Stop();
        _timer = Application.Current!.Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += (_, _) =>
        {
            if (CurrentSession?.Status == GameStatus.InProgress)
            {
                CurrentSession.Elapsed = CurrentSession.Elapsed.Add(TimeSpan.FromSeconds(1));
            }
        };
        _timer.Start();
    }

    private void StopTimer()
    {
        _timer?.Stop();
        _timer = null;
    }

    private static int[,] BoardTo2DArray(SudokuBoard board)
    {
        var result = new int[9, 9];
        for (var row = 0; row < 9; row++)
        {
            for (var col = 0; col < 9; col++)
            {
                result[row, col] = board.GetCell(row, col).Value;
            }
        }

        return result;
    }

    private static void UpdateScoreFromBoard(GameSession session)
    {
        var board = session.Board;
        var solvedUserCells = 0;
        for (var row = 0; row < 9; row++)
        {
            for (var col = 0; col < 9; col++)
            {
                var cell = board.GetCell(row, col);
                if (cell.IsGiven || cell.Value == 0)
                {
                    continue;
                }

                var solutionValue = board.SolutionString[row * 9 + col] - '0';
                if (cell.Value == solutionValue)
                {
                    solvedUserCells++;
                }
            }
        }

        session.Score = solvedUserCells * GameConstants.ScorePerCorrectCellByDifficulty[session.Difficulty];
    }

    private async Task<GameSession> CreateSessionAsync(Difficulty difficulty)
    {
        var puzzleRecord = await _puzzleService.GetPuzzleAsync(difficulty);

        if (puzzleRecord is null)
            throw new InvalidOperationException($"Failed to load puzzle for {difficulty} difficulty");

        var board = new SudokuBoard(puzzleRecord.Puzzle, puzzleRecord.Solution);
        return new GameSession(board, difficulty)
        {
            PuzzleId = puzzleRecord.Id == 0 ? null : puzzleRecord.Id
        };
    }

    private static async Task PulseErrorBorderAsync(SudokuCell cell)
    {
        for (var i = 0; i < 6; i++)
        {
            MainThread.BeginInvokeOnMainThread(() => cell.IsErrorPulse = true);
            await Task.Delay(100);
            MainThread.BeginInvokeOnMainThread(() => cell.IsErrorPulse = false);
            await Task.Delay(100);
        }

        MainThread.BeginInvokeOnMainThread(() => cell.IsErrorPulse = false);
    }
}
