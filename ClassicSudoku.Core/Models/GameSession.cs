using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Enums;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassicSudoku.Core.Models;

public partial class GameSession : ObservableObject
{
    public Guid SessionId { get; init; } = Guid.NewGuid();
    public SudokuBoard Board { get; }
    public Difficulty Difficulty { get; }
    public DateTime StartedAt { get; init; } = DateTime.UtcNow;
    public int? PuzzleId { get; init; }

    [ObservableProperty] private GameStatus status = GameStatus.InProgress;
    [ObservableProperty] private int mistakeCount;
    [ObservableProperty] private int hintsUsed;
    [ObservableProperty] private TimeSpan elapsed;
    [ObservableProperty] private int score;
    [ObservableProperty] private bool canUndo;
    [ObservableProperty] private bool canRedo;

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
