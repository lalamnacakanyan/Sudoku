using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;

namespace ClassicSudoku.Services.Interfaces;

public interface IPuzzleService
{
    Task<PuzzleRecord> GetPuzzleAsync(Difficulty difficulty);
    bool ValidateSolution(SudokuBoard board, string solution);
}
