using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;
using ClassicSudoku.Core.Constants;
using ClassicSudoku.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace ClassicSudoku.ViewModels;

public partial class GameViewModel : Base.BaseViewModel, IQueryAttributable
{
    private readonly IGameService _gameService;
    private GameSession? _boundSession;
    private Difficulty? _requestedDifficulty;

    [ObservableProperty]
    private IReadOnlyList<SudokuCell> cells = Array.Empty<SudokuCell>();

    [ObservableProperty]
    private string timerText = "00:00";

    [ObservableProperty]
    private int mistakeCount;

    [ObservableProperty]
    private int mistakeLimit = 3;

    [ObservableProperty]
    private string difficultyText = string.Empty;

    [ObservableProperty]
    private int score;

    [ObservableProperty]
    private bool isNoteMode;

    [ObservableProperty]
    private int selectedNumber;

    [ObservableProperty]
    private GameStatus gameStatus;

    [ObservableProperty]
    private bool showWinDialog;

    [ObservableProperty]
    private bool showLoseDialog;

    [ObservableProperty]
    private string winSummary = string.Empty;

    [ObservableProperty]
    private int hintRemaining = GameConstants.MaxHints;

    [ObservableProperty]
    private bool showPauseOverlay;

    [ObservableProperty]
    private string pauseButtonText = "Pause";

    public ObservableCollection<NumberPadItem> NumberPadItems { get; } = new();

    public GameViewModel(IGameService gameService)
    {
        _gameService = gameService;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _requestedDifficulty = TryGetRequestedDifficulty(query);
    }

    public override async Task OnNavigatedToAsync(IDictionary<string, object>? query = null)
    {
        await base.OnNavigatedToAsync(query);

        if (query is not null)
        {
            _requestedDifficulty ??= TryGetRequestedDifficulty(query);
        }

        if (_requestedDifficulty is Difficulty difficulty)
        {
            IsBusy = true;
            try
            {
                // Let the page render the loading overlay before starting heavy initialization.
                await Task.Yield();
                await _gameService.StartNewGameAsync(difficulty);
            }
            finally
            {
                _requestedDifficulty = null;
                IsBusy = false;
            }
        }

        BindToCurrentSession();
    }

    public override Task OnNavigatedFromAsync()
    {
        UnbindSession();
        return Task.CompletedTask;
    }

    private void BindToCurrentSession()
    {
        var session = _gameService.CurrentSession;
        if (session is null)
        {
            return;
        }

        if (ReferenceEquals(_boundSession, session))
        {
            return;
        }

        UnbindSession();
        _boundSession = session;
        session.PropertyChanged += SessionOnPropertyChanged;

        DifficultyText = session.Difficulty.ToString();
        TimerText = session.Elapsed.ToString(@"mm\:ss");
        MistakeLimit = session.MistakeLimit;
        GameStatus = session.Status;
        Score = session.Score;
        IsNoteMode = _gameService.IsNotesMode;
        SelectedNumber = 0;

        var cellList = new SudokuCell[81];
        var index = 0;
        for (var row = 0; row < 9; row++)
        {
            for (var col = 0; col < 9; col++)
            {
                cellList[index++] = session.Board?.GetCell(row, col) ?? new SudokuCell();
            }
        }

        // Ensure UI updates are minimal
        MainThread.BeginInvokeOnMainThread(() => {
            Cells = cellList;
            UpdateMistakeDisplay();
            UpdateHintDisplay();
            UpdatePauseState();
            UpdateNumberPad();
            UpdateOutcomeOverlay();
        });
    }

    private void UnbindSession()
    {
        if (_boundSession is null)
        {
            return;
        }

        _boundSession.PropertyChanged -= SessionOnPropertyChanged;
        _boundSession = null;
    }

    private void SessionOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GameSession.MistakeCount))
        {
            UpdateMistakeDisplay();
        }

        if (e.PropertyName == nameof(GameSession.Elapsed) && _gameService.CurrentSession is not null)
        {
            TimerText = _gameService.CurrentSession.Elapsed.ToString(@"mm\:ss");
            Score = _gameService.CurrentSession.Score;
        }

        if (e.PropertyName == nameof(GameSession.Score) && _gameService.CurrentSession is not null)
        {
            Score = _gameService.CurrentSession.Score;
        }

        if (e.PropertyName == nameof(GameSession.HintsUsed))
        {
            UpdateHintDisplay();
        }

        if (e.PropertyName == nameof(GameSession.Status) && _gameService.CurrentSession is not null)
        {
            GameStatus = _gameService.CurrentSession.Status;
            HintCommand.NotifyCanExecuteChanged();
            TogglePauseCommand.NotifyCanExecuteChanged();
            UpdatePauseState();
            UpdateOutcomeOverlay();
        }
    }

    [RelayCommand]
    private void CellTapped(SudokuCell? cell)
    {
        if (cell is null || GameStatus != GameStatus.InProgress)
        {
            return;
        }

        _gameService.SelectCell(cell.Row, cell.Column);
        SelectedNumber = 0;
        UpdateNumberPad();
    }

    [RelayCommand]
    private void NumberTapped(int number)
    {
        if (GameStatus != GameStatus.InProgress)
        {
            return;
        }

        SelectedNumber = number;

        if (_gameService.SelectedCell is not null)
        {
            if (IsNoteMode)
            {
                _gameService.ToggleNote(number);
            }
            else
            {
                _gameService.EnterNumber(number);
            }
        }

        UpdateNumberPad();
    }

    [RelayCommand]
    private void Erase()
    {
        if (GameStatus != GameStatus.InProgress)
        {
            return;
        }

        _gameService.EraseCell();
        UpdateNumberPad();
    }

    [RelayCommand]
    private void Undo()
    {
        if (GameStatus != GameStatus.InProgress)
        {
            return;
        }

        _gameService.Undo();
        UpdateNumberPad();
    }

    [RelayCommand(CanExecute = nameof(CanHint))]
    private void Hint()
    {
        var hint = _gameService.GetHint();
        if (hint is null)
        {
            return;
        }

        UpdateHintDisplay();
        UpdateNumberPad();
    }

    [RelayCommand]
    private void ToggleNoteMode()
    {
        if (GameStatus != GameStatus.InProgress)
        {
            return;
        }

        IsNoteMode = !IsNoteMode;
        _gameService.ToggleNotesMode(IsNoteMode);
    }

    [RelayCommand(CanExecute = nameof(CanTogglePause))]
    private void TogglePause()
    {
        if (GameStatus == GameStatus.InProgress)
        {
            _gameService.PauseGame();
        }
        else if (GameStatus == GameStatus.Paused)
        {
            _gameService.ResumeGame();
        }

        UpdatePauseState();
    }

    [RelayCommand]
    private async Task BackToHome()
    {
        _gameService.PauseGame();
        ShowPauseOverlay = false;  // Pause silently, don't show dialog
        await Shell.Current.GoToAsync("//home");
    }

    [RelayCommand]
    private async Task WinHome()
    {
        ShowWinDialog = false;
        await Shell.Current.GoToAsync("//home");
    }

    [RelayCommand]
    private async Task WinNewGame()
    {
        ShowWinDialog = false;
        await Shell.Current.GoToAsync("difficulty");
    }

    [RelayCommand]
    private async Task LoseHome()
    {
        ShowLoseDialog = false;
        await Shell.Current.GoToAsync("//home");
    }

    [RelayCommand]
    private async Task LoseNewGame()
    {
        ShowLoseDialog = false;
        await Shell.Current.GoToAsync("difficulty");
    }

    [RelayCommand]
    private async Task TryAgain()
    {
        var difficulty = _gameService.CurrentSession?.Difficulty;
        ShowLoseDialog = false;

        if (difficulty is null)
        {
            await Shell.Current.GoToAsync("difficulty");
            return;
        }

        await _gameService.StartNewGameAsync(difficulty.Value);
        BindToCurrentSession();
    }

    private void UpdateMistakeDisplay()
    {
        MistakeCount = _gameService.CurrentSession?.MistakeCount ?? 0;
    }

    partial void OnHintRemainingChanged(int value)
    {
        HintCommand.NotifyCanExecuteChanged();
    }

    private bool CanHint()
    {
        return HintRemaining > 0 && GameStatus == GameStatus.InProgress;
    }

    private bool CanTogglePause()
    {
        return GameStatus is GameStatus.InProgress or GameStatus.Paused;
    }

    private void UpdateHintDisplay()
    {
        var used = _gameService.CurrentSession?.HintsUsed ?? 0;
        HintRemaining = Math.Max(0, GameConstants.MaxHints - used);
    }

    private void UpdateNumberPad()
    {
        NumberPadItems.Clear();
        for (var number = 1; number <= 9; number++)
        {
            var remaining = CountRemaining(number);
            NumberPadItems.Add(new NumberPadItem(number, remaining, remaining == 0, number == SelectedNumber));
        }
    }

    private int CountRemaining(int number)
    {
        var session = _gameService.CurrentSession;
        if (session is null)
        {
            return 9;
        }

        var placed = 0;
        var board = session.Board;
        for (var row = 0; row < 9; row++)
        {
            for (var col = 0; col < 9; col++)
            {
                var cell = board.GetCell(row, col);
                if (cell.Value != number)
                {
                    continue;
                }

                var solutionValue = board.SolutionString[row * 9 + col] - '0';
                if (solutionValue == number)
                {
                    placed++;
                }
            }
        }

        return Math.Max(0, 9 - placed);
    }

    private void UpdateOutcomeOverlay()
    {
        var session = _gameService.CurrentSession;
        if (session is null)
        {
            ShowWinDialog = false;
            ShowLoseDialog = false;
            return;
        }

        ShowWinDialog = session.Status == GameStatus.Won;
        ShowLoseDialog = session.Status == GameStatus.Lost;

        if (!ShowWinDialog)
        {
            WinSummary = string.Empty;
            return;
        }

        var rating = session.MistakeCount == 0 ? "***" : session.MistakeCount == 1 ? "**" : "*";
        WinSummary = $"Mistakes: {session.MistakeCount} | Rating: {rating}";
    }

    private void UpdatePauseState()
    {
        ShowPauseOverlay = GameStatus == GameStatus.Paused;
        PauseButtonText = GameStatus == GameStatus.Paused ? "Resume" : "Pause";
    }

    private static Difficulty? TryGetRequestedDifficulty(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("difficulty", out var rawValue) || rawValue is null)
        {
            return null;
        }

        if (rawValue is Difficulty enumValue)
        {
            return enumValue;
        }

        if (rawValue is string text && Enum.TryParse<Difficulty>(text, true, out var parsed))
        {
            return parsed;
        }

        if (rawValue is int intValue && Enum.IsDefined(typeof(Difficulty), intValue))
        {
            return (Difficulty)intValue;
        }

        return null;
    }
}

public sealed record NumberPadItem(int Number, int Remaining, bool IsCompleted, bool IsSelected);


