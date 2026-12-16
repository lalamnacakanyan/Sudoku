namespace ClassicSudoku.Core.Logic;

/// <summary>Result of rating a puzzle: how far plain "singles" logic gets.</summary>
public readonly record struct PuzzleRating(int Clues, bool SolvableBySingles, int SinglesSteps);

/// <summary>
/// Fast bitmask backtracking solver (most-constrained-cell first). Pure logic, no UI dependencies.
/// Grids are 81-length int arrays, row-major, 0 = empty.
/// </summary>
public static class SudokuSolver
{
    private const int All = 0x3FE; // bits 1..9

    private static readonly int[] RowOf = Enumerable.Range(0, 81).Select(i => i / 9).ToArray();
    private static readonly int[] ColOf = Enumerable.Range(0, 81).Select(i => i % 9).ToArray();
    private static readonly int[] BoxOf = Enumerable.Range(0, 81).Select(i => i / 27 * 3 + i % 9 / 3).ToArray();

    public static int[] ToFlat(int[,] board)
    {
        var flat = new int[81];
        for (var i = 0; i < 81; i++) flat[i] = board[i / 9, i % 9];
        return flat;
    }

    public static int[] ToFlat(string board)
    {
        if (board is null || board.Length != 81) throw new ArgumentException("Board must be 81 characters.", nameof(board));
        var flat = new int[81];
        for (var i = 0; i < 81; i++)
        {
            var d = board[i] - '0';
            if (d is < 0 or > 9) throw new ArgumentException("Board may only contain digits 0-9.", nameof(board));
            flat[i] = d;
        }
        return flat;
    }

    /// <summary>True when no given digit conflicts with another one in its row, column or box.</summary>
    public static bool IsConsistent(int[] grid)
    {
        Span<int> rows = stackalloc int[9];
        Span<int> cols = stackalloc int[9];
        Span<int> boxes = stackalloc int[9];
        for (var i = 0; i < 81; i++)
        {
            var v = grid[i];
            if (v is < 0 or > 9) return false;
            if (v == 0) continue;
            var bit = 1 << v;
            if ((rows[RowOf[i]] & bit) != 0 || (cols[ColOf[i]] & bit) != 0 || (boxes[BoxOf[i]] & bit) != 0) return false;
            rows[RowOf[i]] |= bit;
            cols[ColOf[i]] |= bit;
            boxes[BoxOf[i]] |= bit;
        }
        return true;
    }

    /// <summary>Counts solutions, stopping as soon as <paramref name="limit"/> is reached. Invalid grids give 0.</summary>
    public static int CountSolutions(int[] grid, int limit = 2)
    {
        if (grid.Length != 81 || !IsConsistent(grid)) return 0;
        var work = (int[])grid.Clone();
        var rows = new int[9]; var cols = new int[9]; var boxes = new int[9];
        for (var i = 0; i < 81; i++)
        {
            if (work[i] == 0) continue;
            var bit = 1 << work[i];
            rows[RowOf[i]] |= bit; cols[ColOf[i]] |= bit; boxes[BoxOf[i]] |= bit;
        }
        var count = 0;
        Search(work, rows, cols, boxes, limit, ref count, null);
        return count;
    }

    /// <summary>Returns the first solution found, or null when unsolvable / inconsistent.</summary>
    public static int[]? Solve(int[] grid)
    {
        if (grid.Length != 81 || !IsConsistent(grid)) return null;
        var work = (int[])grid.Clone();
        var rows = new int[9]; var cols = new int[9]; var boxes = new int[9];
        for (var i = 0; i < 81; i++)
        {
            if (work[i] == 0) continue;
            var bit = 1 << work[i];
            rows[RowOf[i]] |= bit; cols[ColOf[i]] |= bit; boxes[BoxOf[i]] |= bit;
        }
        var count = 0;
        int[]? found = null;
        Search(work, rows, cols, boxes, 1, ref count, s => found = s);
        return found;
    }

    private static void Search(int[] g, int[] rows, int[] cols, int[] boxes, int limit, ref int count, Action<int[]>? onSolution)
    {
        if (count >= limit) return;

        var best = -1;
        var bestMask = 0;
        var bestCount = 10;
        for (var i = 0; i < 81; i++)
        {
            if (g[i] != 0) continue;
            var mask = All & ~(rows[RowOf[i]] | cols[ColOf[i]] | boxes[BoxOf[i]]);
            var c = System.Numerics.BitOperations.PopCount((uint)mask);
            if (c == 0) return;
            if (c < bestCount)
            {
                best = i; bestMask = mask; bestCount = c;
                if (c == 1) break;
            }
        }

        if (best < 0)
        {
            count++;
            onSolution?.Invoke((int[])g.Clone());
            return;
        }

        var r = RowOf[best]; var cc = ColOf[best]; var b = BoxOf[best];
        while (bestMask != 0 && count < limit)
        {
            var bit = bestMask & -bestMask;
            bestMask &= bestMask - 1;
            var v = System.Numerics.BitOperations.TrailingZeroCount(bit);
            g[best] = v;
            rows[r] |= bit; cols[cc] |= bit; boxes[b] |= bit;
            Search(g, rows, cols, boxes, limit, ref count, onSolution);
            rows[r] &= ~bit; cols[cc] &= ~bit; boxes[b] &= ~bit;
            g[best] = 0;
        }
    }

    /// <summary>
    /// Rates a puzzle by trying to solve it with naked singles + hidden singles only.
    /// Harder puzzles are those where this stalls (they need pairs, fish, guessing, ...).
    /// </summary>
    public static PuzzleRating Rate(int[] grid)
    {
        var g = (int[])grid.Clone();
        var clues = g.Count(v => v != 0);
        var steps = 0;
        var progress = true;
        while (progress)
        {
            progress = false;
            var cand = new int[81];
            var rows = new int[9]; var cols = new int[9]; var boxes = new int[9];
            for (var i = 0; i < 81; i++)
            {
                if (g[i] == 0) continue;
                var bit = 1 << g[i];
                rows[RowOf[i]] |= bit; cols[ColOf[i]] |= bit; boxes[BoxOf[i]] |= bit;
            }
            for (var i = 0; i < 81; i++)
                cand[i] = g[i] != 0 ? 0 : All & ~(rows[RowOf[i]] | cols[ColOf[i]] | boxes[BoxOf[i]]);

            for (var i = 0; i < 81; i++)
            {
                if (g[i] != 0) continue;
                if (cand[i] == 0) return new PuzzleRating(clues, false, steps); // contradiction
                if (System.Numerics.BitOperations.PopCount((uint)cand[i]) == 1)
                {
                    g[i] = System.Numerics.BitOperations.TrailingZeroCount(cand[i]);
                    steps++; progress = true;
                    break;
                }
            }
            if (progress) continue;

            // hidden singles: a digit with exactly one possible cell in a unit
            for (var unit = 0; unit < 27 && !progress; unit++)
            {
                var cells = UnitCells(unit);
                for (var d = 1; d <= 9 && !progress; d++)
                {
                    var bit = 1 << d;
                    var where = -1; var n = 0; var placed = false;
                    foreach (var i in cells)
                    {
                        if (g[i] == d) { placed = true; break; }
                        if (g[i] == 0 && (cand[i] & bit) != 0) { where = i; n++; }
                    }
                    if (!placed && n == 1)
                    {
                        g[where] = d; steps++; progress = true;
                    }
                }
            }
        }

        return new PuzzleRating(clues, g.All(v => v != 0), steps);
    }

    private static int[] UnitCells(int unit)
    {
        var cells = new int[9];
        for (var k = 0; k < 9; k++)
        {
            cells[k] = unit < 9 ? unit * 9 + k
                : unit < 18 ? k * 9 + (unit - 9)
                : ((unit - 18) / 3 * 3 + k / 3) * 9 + (unit - 18) % 3 * 3 + k % 3;
        }
        return cells;
    }
}
