using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;

namespace ClassicSudoku.Services.Interfaces;

public interface IGameService
{
    GameSession? CurrentSession { get; }
    SudokuCell? SelectedCell { get; }
    Task<GameSession> StartGameAsync(Difficulty difficulty);
    Task<GameSession> StartNewGameAsync(Difficulty difficulty);
    void PauseGame();
    void ResumeGame();
    void SelectCell(int row, int col);
    void EnterNumber(int number);
    void ToggleNote(int number);
    void EraseCell();
    (int row, int col)? GetHint();
    bool MakeMove(int row, int column, int value);
    bool Undo();
    bool Hint();
    void ToggleNotesMode(bool enabled);
    bool IsNotesMode { get; }
}
