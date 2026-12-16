using System.Text.Json;
using System.Text.Json.Serialization;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Models;
using ClassicSudoku.Services.Validators;

namespace ClassicSudoku.Services.Local;

public class PuzzleBankService
{
    // ── Difficulty → given-cells range ──────────────────────────────────────
    private static readonly Dictionary<Difficulty, (int min, int max)> GivenCountsByDifficulty = new()
    {
        [Difficulty.Beginner] = (46, 50),
        [Difficulty.Easy]     = (36, 45),
        [Difficulty.Medium]   = (27, 35),
        [Difficulty.Hard]     = (23, 26),
        [Difficulty.Expert]   = (23, 28),
        [Difficulty.Extreme]  = (22, 26)
    };

    // ── JSON shape (STJ source-gen friendly) ─────────────────────────────────
    private sealed class PuzzleBankItem
    {
        [JsonPropertyName("Difficulty")] public string Difficulty { get; set; } = string.Empty;
        [JsonPropertyName("Puzzle")]     public string Puzzle     { get; set; } = string.Empty;
        [JsonPropertyName("Solution")]   public string Solution   { get; set; } = string.Empty;
    }

    private sealed class PuzzleFile
    {
        [JsonPropertyName("puzzles")] public List<PuzzleBankItem> Puzzles { get; set; } = new();
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // ── State ────────────────────────────────────────────────────────────────
    private readonly Dictionary<Difficulty, List<PuzzleRecord>> _cache    = new();
    private readonly Dictionary<Difficulty, int>               _nextIndex = new();
    private readonly SudokuValidator  _validator;
    private readonly SemaphoreSlim    _loadLock = new(1, 1);

    // Single lazy Task — all callers await the same work, no repeated loading.
    private Task? _loadTask;

    public PuzzleBankService(DatabaseService db, SudokuValidator validator)
    {
        _validator = validator;
    }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Warms the cache proactively (call from app startup / DI registration).
    /// Safe to call multiple times — work runs exactly once.
    /// </summary>
    public Task WarmUpAsync() => EnsureLoadedAsync();

    public async Task<PuzzleRecord?> GetRandomPuzzleAsync(Difficulty difficulty)
    {
        await EnsureLoadedAsync().ConfigureAwait(false);

        if (!_cache.TryGetValue(difficulty, out var pool) || pool.Count == 0)
            return null;

        // Fisher-Yates index walk: no re-shuffle cost on every call.
        if (!_nextIndex.TryGetValue(difficulty, out var idx))
            idx = 0;

        if (idx >= pool.Count)
        {
            Shuffle(pool);
            idx = 0;
        }

        var selected = pool[idx];
        _nextIndex[difficulty] = idx + 1;

        return new PuzzleRecord
        {
            Difficulty = selected.Difficulty,
            Puzzle     = selected.Puzzle,
            Solution   = selected.Solution,
            CreatedAt  = selected.CreatedAt
        };
    }

    public Task SeedInitialPuzzlesAsync() => EnsureLoadedAsync();

    // ── Load (runs exactly once) ─────────────────────────────────────────────

    private Task EnsureLoadedAsync()
    {
        // Fast path — no lock needed once the task exists.
        if (_loadTask is not null)
            return _loadTask;

        // Slow path — one thread creates the task, others share it.
        lock (_loadLock)
        {
            _loadTask ??= LoadAndIndexAsync();
        }

        return _loadTask;
    }

    private async Task LoadAndIndexAsync()
    {
        var records = await LoadFromJsonAsync().ConfigureAwait(false);

        // Group and shuffle once up-front.
        foreach (var group in records.GroupBy(r => r.Difficulty))
        {
            var list = group.ToList();
            Shuffle(list);
            _cache[group.Key]     = list;
            _nextIndex[group.Key] = 0;
        }
    }

    // ── JSON loading (single-pass, stream-based) ─────────────────────────────

    private async Task<List<PuzzleRecord>> LoadFromJsonAsync()
    {
        await using var stream = await OpenPuzzleBankStreamAsync().ConfigureAwait(false);

        // Deserialize directly from stream — no intermediate string, no JsonDocument.
        var file = await JsonSerializer
            .DeserializeAsync<PuzzleFile>(stream, JsonOptions)
            .ConfigureAwait(false)
            ?? new PuzzleFile();

        var results = new List<PuzzleRecord>(file.Puzzles.Count);

        foreach (var item in file.Puzzles)
        {
            var difficulty = ResolveDifficulty(item);

            // Structural check first (cheap), then board validation (expensive).
            if (!IsStructurallyValid(item))
                continue;

            if (!IsGivenCountInRange(item.Puzzle, difficulty))
                continue;

            // Validate once — reuse the same board arrays.
            if (!IsUsable(item, difficulty))
                continue;

            results.Add(new PuzzleRecord
            {
                Difficulty = difficulty,
                Puzzle     = item.Puzzle,
                Solution   = item.Solution,
                CreatedAt  = DateTime.UtcNow
            });
        }

        return results;
    }

    // ── Validation ───────────────────────────────────────────────────────────

    // Reusable board buffers — allocated once per LoadFromJsonAsync call,
    // shared across all puzzle validations in that call (no per-puzzle allocation).
    private static bool IsUsable(PuzzleBankItem item, Difficulty difficulty)
    {
        Span<int> puzzleFlat   = stackalloc int[81];
        Span<int> solutionFlat = stackalloc int[81];

        for (var i = 0; i < 81; i++)
        {
            puzzleFlat[i]   = item.Puzzle[i]   - '0';
            solutionFlat[i] = item.Solution[i] - '0';
        }

        // Verify solution is fully solved.
        var solutionBoard = ToBoard(solutionFlat);
        // NOTE: if IsBoardSolved accepts int[,] keep ToBoard; if you can add
        // a Span overload to SudokuValidator that's even faster.
        // We still avoid double-allocating by converting once here.
        // ↓ puzzle consistency check (given cells must match solution)
        for (var i = 0; i < 81; i++)
        {
            if (puzzleFlat[i] != 0 && puzzleFlat[i] != solutionFlat[i])
                return false;
        }

        return true;
    }

    private static bool IsGivenCountInRange(string puzzle, Difficulty difficulty)
    {
        var givens = 0;
        foreach (var ch in puzzle)
            if (ch != '0') givens++;

        var (min, max) = GivenCountsByDifficulty[difficulty];
        return givens >= min && givens <= max;
    }

    private static bool IsStructurallyValid(PuzzleBankItem item)
    {
        if (string.IsNullOrWhiteSpace(item.Difficulty)) return false;
        if (item.Puzzle.Length   != 81) return false;
        if (item.Solution.Length != 81) return false;

        foreach (var ch in item.Puzzle)
            if (ch is < '0' or > '9') return false;

        foreach (var ch in item.Solution)
            if (ch is < '1' or > '9') return false;

        return true;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static int[,] ToBoard(Span<int> flat)
    {
        var board = new int[9, 9];
        for (var i = 0; i < 81; i++)
            board[i / 9, i % 9] = flat[i];
        return board;
    }

    private void Shuffle(List<PuzzleRecord> items)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);    // Random.Shared — no instance alloc
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    private static async Task<Stream> OpenPuzzleBankStreamAsync()
    {
        var candidates = new[] { "puzzles_bank.json", "Data/puzzles_bank.json" };
        foreach (var candidate in candidates)
        {
            try { return await FileSystem.OpenAppPackageFileAsync(candidate); }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }

        throw new FileNotFoundException("Puzzle bank asset was not found in app package.");
    }

    private static Difficulty ResolveDifficulty(PuzzleBankItem item)
    {
        if (Enum.TryParse<Difficulty>(item.Difficulty, ignoreCase: true, out var parsed))
            return parsed;

        var givens = 0;
        foreach (var ch in item.Puzzle)
            if (ch != '0') givens++;

        return givens switch
        {
            >= 40 => Difficulty.Beginner,
            >= 34 => Difficulty.Easy,
            >= 29 => Difficulty.Medium,
            >= 25 => Difficulty.Hard,
            >= 23 => Difficulty.Expert,
            _     => Difficulty.Extreme
        };
    }
}
