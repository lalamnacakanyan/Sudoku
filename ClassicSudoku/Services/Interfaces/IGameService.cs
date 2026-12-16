using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Logic;
using ClassicSudoku.Core.Models;

namespace ClassicSudoku.Services.Interfaces;

public interface IGameService
{
    GameSession? CurrentSession { get; }
    GameEngine? Engine { get; }
    SudokuCell? SelectedCell { get; }
    bool IsNotesMode { get; }

    /// <summary>Raised once when a game ends. true = won.</summary>
    event EventHandler<bool>? GameFinished;

    Task<GameSession> StartNewGameAsync(Difficulty difficulty);

    /// <summary>Loads an unfinished game saved on this device (it comes back Paused). False when there is none.</summary>
    Task<bool> RestoreSavedGameAsync();

    void PauseGame();
    void ResumeGame();
    void SelectCell(int row, int col);
    void EnterNumber(int number);
    void ToggleNote(int number);
    void EraseCell();
    bool Undo();
    bool Redo();
    void ToggleNotesMode(bool enabled);

    /// <summary>Called when the app goes to the background: pauses the timer and saves immediately.</summary>
    void OnAppBackgrounded();

    /// <summary>
    /// Stops the clock while a full-screen ad is on screen (so the ad time is not counted and the
    /// lifecycle callbacks caused by the ad do not leave the game paused). Dispose to continue.
    /// </summary>
    IDisposable BeginAdBreak();
}
