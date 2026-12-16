using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;
using ClassicSudoku.Services.Interfaces;
using System.Collections.Concurrent;

namespace ClassicSudoku.Services.Local;

public class PuzzleService : IPuzzleService
{
    private readonly PuzzleBankService        _bank;
    private readonly PuzzleGeneratorService   _generator;

    // One slot per difficulty. Null = not yet prefetched.
    private readonly ConcurrentDictionary<Difficulty, Task<PuzzleRecord>> _prefetch = new();

    public PuzzleService(PuzzleBankService puzzleBankService, PuzzleGeneratorService generatorService)
    {
        _bank      = puzzleBankService;
        _generator = generatorService;

        // Warm the JSON cache first (single shared task), THEN fan-out prefetch.
        // This way all difficulty tasks share one JSON load instead of racing on the lock.
        var warmUp = _bank.WarmUpAsync();
        foreach (var difficulty in Enum.GetValues<Difficulty>())
        {
            var d = difficulty; // capture
            _prefetch[d] = warmUp.ContinueWith(
                _ => LoadPuzzleAsync(d),
                TaskContinuationOptions.ExecuteSynchronously).Unwrap();
        }
    }

    // ── IPuzzleService ───────────────────────────────────────────────────────

    public async Task<PuzzleRecord> GetPuzzleAsync(Difficulty difficulty)
    {
        // Consume prefetched result (or wait if still loading).
        PuzzleRecord puzzle;
        if (_prefetch.TryRemove(difficulty, out var pending))
        {
            puzzle = await pending.ConfigureAwait(false);
        }
        else
        {
            puzzle = await LoadPuzzleAsync(difficulty).ConfigureAwait(false);
        }

        // Immediately queue the next puzzle so the next call is instant.
        _prefetch.TryAdd(difficulty, LoadPuzzleAsync(difficulty));

        return puzzle;
    }

    public bool ValidateSolution(SudokuBoard board, string solution)
        => board.ToBoardString() == solution;

    // ── Internal ─────────────────────────────────────────────────────────────

    private async Task<PuzzleRecord> LoadPuzzleAsync(Difficulty difficulty)
    {
        try
        {
            var record = await _bank.GetRandomPuzzleAsync(difficulty).ConfigureAwait(false);
            if (record is not null)
                return record;
        }
        catch
        {
            // Bank unavailable — fall through to generator.
        }

        return _generator.Generate(difficulty);
    }
}
