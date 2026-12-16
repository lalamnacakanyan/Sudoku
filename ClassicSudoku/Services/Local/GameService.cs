using System.Diagnostics;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Logic;
using ClassicSudoku.Core.Models;
using ClassicSudoku.Services.Interfaces;
using ClassicSudoku.Services.Persistence;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassicSudoku.Services.Local;

/// <summary>
/// MAUI shell around <see cref="GameEngine"/>: owns the UI timer, saves/restores the game on this
/// device, records results and handles app lifecycle. All rules live in the core library.
/// </summary>
public class GameService : ObservableObject, IGameService
{
    private static readonly TimeSpan SaveDebounce = TimeSpan.FromMilliseconds(400);
    private const int PeriodicSaveSeconds = 15;

    private readonly IPuzzleService _puzzleService;
    private readonly SudokuValidator _validator;
    private readonly IStatsService _statsService;
    private readonly JsonFileStore<GameSnapshot> _store = new("game_state.json");
    private readonly SemaphoreSlim _warmupLock = new(1, 1);
    private readonly object _saveGate = new();
    private bool _isPrewarmed;

    private IDispatcherTimer? _timer;
    private long _lastTickStamp;
    private int _secondsSinceSave;
    private CancellationTokenSource? _saveDelay;
    private int _adBreaks;
    private bool _wasRunningBeforeAdBreak;

    private GameSession? _currentSession;
    private SudokuCell? _selectedCell;

    public GameSession? CurrentSession
    {
        get => _currentSession;
        private set => SetProperty(ref _currentSession, value);
    }

    public SudokuCell? SelectedCell
    {
        get => _selectedCell;
        private set => SetProperty(ref _selectedCell, value);
    }

    public GameEngine? Engine { get; private set; }
    public bool IsNotesMode => Engine?.IsNotesMode ?? false;
    public event EventHandler<bool>? GameFinished;

    public GameService(IPuzzleService puzzleService, SudokuValidator validator, IStatsService statsService)
    {
        _puzzleService = puzzleService;
        _validator = validator;
        _statsService = statsService;
    }

    // ── start / restore ──────────────────────────────────────────────────────

    public async Task<GameSession> StartNewGameAsync(Difficulty difficulty)
    {
        var record = await _puzzleService.GetPuzzleAsync(difficulty)
            ?? throw new InvalidOperationException($"Failed to load puzzle for {difficulty} difficulty");

        Attach(GameEngine.Create(difficulty, record.Puzzle, record.Solution,
            record.Id == 0 ? null : record.Id, _validator));
        SaveNow();
        StartTimer();
        return CurrentSession!;
    }

    public Task<bool> RestoreSavedGameAsync()
    {
        if (Engine is not null) return Task.FromResult(true);
        var snapshot = _store.Load();
        if (snapshot is null) return Task.FromResult(false);

        try
        {
            Attach(GameEngine.Restore(snapshot, _validator)); // restored as Paused
            return Task.FromResult(true);
        }
        catch
        {
            _store.Delete(); // corrupt save: start clean instead of crashing
            return Task.FromResult(false);
        }
    }

    private void Attach(GameEngine engine)
    {
        StopTimer();
        if (Engine is not null)
        {
            Engine.StateChanged -= OnEngineStateChanged;
            Engine.Finished -= OnEngineFinished;
        }

        Engine = engine;
        engine.StateChanged += OnEngineStateChanged;
        engine.Finished += OnEngineFinished;
        CurrentSession = engine.Session;
        SelectedCell = engine.SelectedCell;
    }

    public async Task PrewarmAsync()
    {
        if (_isPrewarmed) return;
        await _warmupLock.WaitAsync();
        try
        {
            if (_isPrewarmed) return;
            _ = await _puzzleService.GetPuzzleAsync(Difficulty.Beginner);
            _isPrewarmed = true;
        }
        finally
        {
            _warmupLock.Release();
        }
    }

    // ── lifecycle ────────────────────────────────────────────────────────────

    public void PauseGame()
    {
        if (Engine is null) return;
        Engine.Pause();
        StopTimer();
        SaveNow();
    }

    public void ResumeGame()
    {
        if (Engine is null) return;
        Engine.Resume();
        if (Engine.Session.Status == GameStatus.InProgress) StartTimer();
    }

    public void OnAppBackgrounded()
    {
        if (_adBreaks > 0) return; // the ad itself pushed the app to the background; BeginAdBreak already paused the clock
        PauseGame();
    }

    public IDisposable BeginAdBreak()
    {
        if (_adBreaks++ == 0)
        {
            _wasRunningBeforeAdBreak = Engine?.Session.Status == GameStatus.InProgress;
            if (_wasRunningBeforeAdBreak) { Engine!.Pause(); StopTimer(); }
        }
        return new AdBreak(this);
    }

    private void EndAdBreak()
    {
        if (--_adBreaks > 0) return;
        if (_wasRunningBeforeAdBreak && Engine?.Session.Status == GameStatus.Paused) ResumeGame();
        _wasRunningBeforeAdBreak = false;
        SaveNow();
    }

    private sealed class AdBreak(GameService owner) : IDisposable
    {
        private int _disposed;
        public void Dispose() { if (Interlocked.Exchange(ref _disposed, 1) == 0) owner.EndAdBreak(); }
    }

    // ── input (all rules are in the engine) ─────────────────────────────────

    public void SelectCell(int row, int col)
    {
        Engine?.SelectCell(row, col);
        SelectedCell = Engine?.SelectedCell;
    }

    public void EnterNumber(int number)
    {
        if (Engine is null) return;
        var outcome = Engine.EnterNumber(number);
        if (outcome == MoveOutcome.Mistake && Engine.SelectedCell is { } cell) _ = PulseErrorBorderAsync(cell);
    }

    public void ToggleNote(int number) => Engine?.ToggleNote(number);
    public void EraseCell() => Engine?.EraseCell();
    public bool Undo() => Engine?.Undo() ?? false;
    public bool Redo() => Engine?.Redo() ?? false;

    public void ToggleNotesMode(bool enabled)
    {
        if (Engine is not null) Engine.IsNotesMode = enabled;
        OnPropertyChanged(nameof(IsNotesMode));
    }

    // ── game end / persistence ───────────────────────────────────────────────

    private void OnEngineFinished(object? sender, bool won)
    {
        StopTimer();
        var session = Engine!.Session;
        _store.Delete(); // finished games are not resumable
        _ = SaveResultAsync(session, won);
        GameFinished?.Invoke(this, won);
    }

    private void OnEngineStateChanged(object? sender, EventArgs e)
    {
        if (Engine?.Session.Status is GameStatus.Won or GameStatus.Lost) return;
        ScheduleSave();
    }

    private void ScheduleSave()
    {
        CancellationTokenSource cts;
        lock (_saveGate)
        {
            _saveDelay?.Cancel();
            cts = _saveDelay = new CancellationTokenSource();
        }

        _ = Task.Delay(SaveDebounce, cts.Token).ContinueWith(t =>
        {
            if (!t.IsCanceled) SaveNow();
        }, TaskScheduler.Default);
    }

    private void SaveNow()
    {
        var engine = Engine;
        if (engine is null || engine.Session.Status is GameStatus.Won or GameStatus.Lost) return;
        try
        {
            _store.Save(engine.CreateSnapshot());
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Saving game failed: {ex.Message}");
        }
    }

    private async Task SaveResultAsync(GameSession session, bool won)
    {
        try
        {
            await _statsService.SaveResultAsync(new GameResult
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
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Saving result failed: {ex.Message}");
        }
    }

    // ── timer: wall-clock based so a slow UI thread never loses/gains time ──

    private void StartTimer()
    {
        StopTimer();
        _lastTickStamp = Stopwatch.GetTimestamp();
        _secondsSinceSave = 0;
        var timer = Application.Current!.Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromSeconds(1);
        timer.Tick += OnTimerTick;
        _timer = timer;
        timer.Start();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var now = Stopwatch.GetTimestamp();
        var delta = Stopwatch.GetElapsedTime(_lastTickStamp, now);
        _lastTickStamp = now;
        Engine?.Tick(delta);

        if (++_secondsSinceSave >= PeriodicSaveSeconds)
        {
            _secondsSinceSave = 0;
            SaveNow();
        }
    }

    private void StopTimer()
    {
        if (_timer is null) return;
        _timer.Tick -= OnTimerTick;
        _timer.Stop();
        _timer = null;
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
