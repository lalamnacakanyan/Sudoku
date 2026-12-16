using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Enums;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassicSudoku.Core.Models;

public class GameSession : ObservableObject
{
    public Guid SessionId { get; init; } = Guid.NewGuid();
    public SudokuBoard Board { get; }
    public Difficulty Difficulty { get; }
    public DateTime StartedAt { get; init; } = DateTime.UtcNow;
    public int? PuzzleId { get; init; }

    private GameStatus _status = GameStatus.InProgress;
    public GameStatus Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
    private int _mistakeCount;
    public int MistakeCount
    {
        get => _mistakeCount;
        set => SetProperty(ref _mistakeCount, value);
    }
    private int _hintsUsed;
    public int HintsUsed
    {
        get => _hintsUsed;
        set => SetProperty(ref _hintsUsed, value);
    }
    private TimeSpan _elapsed;
    public TimeSpan Elapsed
    {
        get => _elapsed;
        set => SetProperty(ref _elapsed, value);
    }
    private int _score;
    public int Score
    {
        get => _score;
        set => SetProperty(ref _score, value);
    }
    private bool _canUndo;
    public bool CanUndo
    {
        get => _canUndo;
        set => SetProperty(ref _canUndo, value);
    }
    private bool _canRedo;
    public bool CanRedo
    {
        get => _canRedo;
        set => SetProperty(ref _canRedo, value);
    }

    public int MistakeLimit => GameConstants.MaxMistakes;
    public bool IsLost => MistakeCount >= MistakeLimit;
    public bool IsWon => Status == GameStatus.Won;

    /// <summary>Most recent action is on top.</summary>
    public Stack<MoveRecord> MoveHistory { get; } = new();
    public Stack<MoveRecord> RedoHistory { get; } = new();

    /// <summary>Reward ids already turned into a hint in this game (guards against double application).</summary>
    public HashSet<Guid> AppliedHintRewards { get; } = new();

    public GameSession(SudokuBoard board, Difficulty difficulty)
    {
        Board = board;
        Difficulty = difficulty;
    }
}
