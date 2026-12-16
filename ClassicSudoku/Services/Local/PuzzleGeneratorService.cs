using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Logic;
using ClassicSudoku.Core.Models;

namespace ClassicSudoku.Services.Local;

/// <summary>Thin app wrapper around the core generator (used when the bundled bank has no puzzle left).</summary>
public class PuzzleGeneratorService
{
    private readonly SudokuGenerator _generator = new();
    private readonly object _gate = new();

    public PuzzleRecord Generate(Difficulty difficulty)
    {
        GeneratedPuzzle p;
        lock (_gate) // SudokuGenerator holds a non-thread-safe Random
        {
            p = _generator.Generate(difficulty);
        }

        return new PuzzleRecord
        {
            Difficulty = difficulty,
            Puzzle = p.Puzzle,
            Solution = p.Solution,
            CreatedAt = DateTime.UtcNow
        };
    }
}
