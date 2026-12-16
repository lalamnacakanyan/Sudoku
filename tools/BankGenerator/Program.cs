// Regenerates ClassicSudoku/Data/puzzles_bank.json with SudokuGenerator.
// Usage: dotnet run --project tools/BankGenerator -- <output.json> [perLevel]
using System.Diagnostics;
using System.Text.Json;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Logic;

var output = args.Length > 0 ? args[0] : "puzzles_bank.json";
var perLevel = args.Length > 1 ? int.Parse(args[1]) : 200;
var gen = new SudokuGenerator();
var seen = new HashSet<string>();
var items = new List<object>();

foreach (var d in Enum.GetValues<Difficulty>())
{
    var sw = Stopwatch.StartNew();
    var n = 0;
    while (n < perLevel)
    {
        var p = gen.Generate(d);
        if (!seen.Add(p.Puzzle)) continue;
        items.Add(new { Difficulty = d.ToString(), p.Puzzle, p.Solution });
        n++;
    }
    Console.WriteLine($"{d}: {perLevel} puzzles in {sw.ElapsedMilliseconds} ms");
}

File.WriteAllText(output, JsonSerializer.Serialize(new { puzzles = items }, new JsonSerializerOptions { WriteIndented = false }));
Console.WriteLine($"Wrote {items.Count} puzzles to {output}");
