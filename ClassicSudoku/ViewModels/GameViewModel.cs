using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;
using ClassicSudoku.Core.Ads;
using ClassicSudoku.Core.Hints;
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
    private readonly IAdService _ads;
    private readonly HintCoordinator _hints;
    private readonly AdFrequencyPolicy _frequency;
    private readonly IAdEntitlement _entitlement;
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
    private int hintRemaining = GameConstants.MaxHintsPerGame;

    [ObservableProperty]
    private bool canUndo;

    [ObservableProperty]
    private bool canRedo;

    /// <summary>True while a rewarded/interstitial ad flow is running (load, show, grant).</summary>
    [ObservableProperty]
    private bool isAdBusy;

    [ObservableProperty]
    private string adStatusText = "Loading ad...";

    [ObservableProperty]
    private bool showPauseOverlay;

    [ObservableProperty]
    private string pauseButtonText = "Pause";

    public ObservableCollection<NumberPadItem> NumberPadItems { get; } = new();

    public GameViewModel(IGameService gameService, IAdService ads, HintCoordinator hints,
        AdFrequencyPolicy frequency, IAdEntitlement entitlement)
    {
        _gameService = gameService;
        _ads = ads;
        _hints = hints;
        _frequency = frequency;
        _entitlement = entitlement;
        _gameService.GameFinished += (_, _) => _frequency.RecordGameFinished();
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
        CanUndo = session.CanUndo;
        CanRedo = session.CanRedo;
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

        // A hint earned earlier (e.g. app killed right after the reward) is applied now; keep the next ad warm.
        if (_gameService.Engine is { } engine && _hints.RecoverPending(engine) > 0)
        {
            UpdateHintDisplay();
        }

        _ads.PreloadRewarded();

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

        if (e.PropertyName == nameof(GameSession.CanUndo)) CanUndo = _gameService.CurrentSession?.CanUndo ?? false;
        if (e.PropertyName == nameof(GameSession.CanRedo)) CanRedo = _gameService.CurrentSession?.CanRedo ?? false;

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

    /// <summary>
    /// Hints exist only as a reward for an optional rewarded ad. Nothing is shown until the player
    /// taps "Watch ad" in the dialog below.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanHint))]
    private async Task Hint()
    {
        var engine = _gameService.Engine;
        if (engine is null || IsAdBusy)
        {
            return;
        }

        if (!engine.CanReceiveHint)
        {
            await AlertAsync("No hints available",
                engine.HintLimitReached
                    ? $"You have used all {GameConstants.MaxHintsPerGame} hints for this game."
                    : "There is nothing left to reveal.",
                "OK");
            return;
        }

        var left = GameConstants.MaxHintsPerGame - engine.Session.HintsUsed;
        var accepted = await AlertAsync("Get a hint",
            $"Watch a short ad to get a hint.\n\nHints left in this game: {left}",
            "Watch ad", "Not now");
        if (!accepted)
        {
            return;
        }

        HintRequestStatus status;
        IsAdBusy = true;
        AdStatusText = _ads.IsRewardedReady ? "Starting ad..." : "Loading ad...";
        UpdatePauseState();
        try
        {
            using (_gameService.BeginAdBreak())
            {
                status = await _hints.RequestHintAsync(engine);
            }
        }
        finally
        {
            IsAdBusy = false;
            UpdatePauseState();
        }

        UpdateHintDisplay();
        UpdateNumberPad();

        switch (status)
        {
            case HintRequestStatus.Granted:
                break;
            case HintRequestStatus.ClosedEarly:
                await AlertAsync("No hint this time", "Watch the whole ad to get a hint.", "OK");
                break;
            case HintRequestStatus.AdUnavailable:
                await AlertAsync("Ad not available", "Ad not available, try again in a moment.", "OK");
                break;
            case HintRequestStatus.NotAllowed:
                await AlertAsync("No hint", "A hint could not be added right now.", "OK");
                break;
        }
    }

    private static async Task<bool> AlertAsync(string title, string message, string accept, string? cancel = null)
    {
        var page = Shell.Current;
        if (page is null)
        {
            return false;
        }

        if (cancel is null)
        {
            await page.DisplayAlertAsync(title, message, accept);
            return true;
        }

        return await page.DisplayAlertAsync(title, message, accept, cancel);
    }

    /// <summary>Called when the player leaves a finished game: the natural break for an interstitial.</summary>
    private async Task ShowInterstitialIfDueAsync()
    {
        if (!_frequency.ShouldShowInterstitial(_entitlement.AdsRemoved))
        {
            return;
        }

        bool shown;
        using (_gameService.BeginAdBreak())
        {
            shown = await _ads.ShowInterstitialAsync();
        }

        if (shown)
        {
            _frequency.RecordInterstitialShown();
        }
    }

    [RelayCommand]
    private void Redo()
    {
        if (GameStatus != GameStatus.InProgress)
        {
            return;
        }

        _gameService.Redo();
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
        await ShowInterstitialIfDueAsync();
        await Shell.Current.GoToAsync("//home");
    }

    [RelayCommand]
    private async Task WinNewGame()
    {
        ShowWinDialog = false;
        await ShowInterstitialIfDueAsync();
        await Shell.Current.GoToAsync("difficulty");
    }

    [RelayCommand]
    private async Task LoseHome()
    {
        ShowLoseDialog = false;
        await ShowInterstitialIfDueAsync();
        await Shell.Current.GoToAsync("//home");
    }

    [RelayCommand]
    private async Task LoseNewGame()
    {
        ShowLoseDialog = false;
        await ShowInterstitialIfDueAsync();
        await Shell.Current.GoToAsync("difficulty");
    }

    [RelayCommand]
    private async Task TryAgain()
    {
        var difficulty = _gameService.CurrentSession?.Difficulty;
        ShowLoseDialog = false;
        await ShowInterstitialIfDueAsync();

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

    partial void OnIsAdBusyChanged(bool value)
    {
        HintCommand.NotifyCanExecuteChanged();
    }

    private bool CanHint()
    {
        return !IsAdBusy && GameStatus == GameStatus.InProgress;
    }

    private bool CanTogglePause()
    {
        return GameStatus is GameStatus.InProgress or GameStatus.Paused;
    }

    private void UpdateHintDisplay()
    {
        var used = _gameService.CurrentSession?.HintsUsed ?? 0;
        HintRemaining = Math.Max(0, GameConstants.MaxHintsPerGame - used);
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
        // During an ad break the game is paused internally but the "Paused" card must not flash.
        ShowPauseOverlay = GameStatus == GameStatus.Paused && !IsAdBusy;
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


