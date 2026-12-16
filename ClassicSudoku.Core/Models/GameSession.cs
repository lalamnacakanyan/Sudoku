using ClassicSudoku.Core.Enums;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassicSudoku.Core.Models;

public partial class GameSession : ObservableObject
{
    public Guid SessionId { get; } = Guid.NewGuid();
    public SudokuBoard Board { get; }
    public Difficulty Difficulty { get; }
    public DateTime StartedAt { get; } = DateTime.UtcNow;
    public int? PuzzleId { get; init; }

    [ObservableProperty] private GameStatus status = GameStatus.InProgress;
    [ObservableProperty] private int mistakeCount;
    [ObservableProperty] private int hintsUsed;
    [ObservableProperty] private TimeSpan elapsed;
    [ObservableProperty] private int score;

    public int MistakeLimit => 3;
    public bool IsLost => MistakeCount >= MistakeLimit;
    public bool IsWon => Status == GameStatus.Won;

    public Stack<MoveRecord> MoveHistory { get; } = new();

    public GameSession(SudokuBoard board, Difficulty difficulty)
    {
        Board = board;
        Difficulty = difficulty;
        Score = 0;
    }
}
