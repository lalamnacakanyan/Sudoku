using ClassicSudoku.Core.Ads;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Logic;

namespace ClassicSudoku.Tests;

public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);
    public void Advance(TimeSpan t) => UtcNow += t;
}

/// <summary>Scriptable IAdService. Each ShowRewardedAsync consumes the next scripted outcome.</summary>
public sealed class FakeAdService : IAdService
{
    public Queue<RewardedAdStatus> Script { get; } = new();
    public int RewardedShown { get; private set; }
    public int PreloadRewardedCalls { get; private set; }
    public int InterstitialShown { get; private set; }
    public bool CanRequestAds { get; set; } = true;
    public bool IsRewardedReady { get; set; } = true;
    public bool IsInterstitialReady { get; set; } = true;
    public bool IsPrivacyOptionsRequired => false;
    /// <summary>When set, the "SDK" fires the reward callback this many extra times for one show.</summary>
    public int ExtraRewardCallbacks { get; set; }
    public Guid? FixedShowId { get; set; }

    public Task InitializeAsync(CancellationToken ct = default) => Task.CompletedTask;
    public void PreloadRewarded() => PreloadRewardedCalls++;
    public void PreloadInterstitial() { }
    public Task ShowPrivacyOptionsAsync() => Task.CompletedTask;

    public Task<RewardedAdResult> ShowRewardedAsync(TimeSpan loadTimeout, Action<Guid>? onRewardEarned = null, CancellationToken ct = default)
    {
        RewardedShown++;
        var status = Script.Count > 0 ? Script.Dequeue() : RewardedAdStatus.Earned;
        var id = FixedShowId ?? Guid.NewGuid();
        if (status == RewardedAdStatus.Earned)
            for (var i = 0; i <= ExtraRewardCallbacks; i++) onRewardEarned?.Invoke(id); // SDK may repeat the callback
        return Task.FromResult(new RewardedAdResult(status, id));
    }

    public Task<bool> ShowInterstitialAsync() { InterstitialShown++; return Task.FromResult(true); }
}

public static class TestPuzzles
{
    // Beginner puzzle from the bundled bank.
    public const string Puzzle   = "208004053700025004104037062007050030003700081415000200649072310371408025580193047";
    public const string Solution = "298614753736825194154937862867251439923746581415389276649572318371468925582193647";

    public static GameEngine NewEngine(int seed = 0) =>
        GameEngine.Create(Difficulty.Beginner, Puzzle, Solution, random: new Random(seed));

    /// <summary>First empty cell of the puzzle plus its correct and one wrong value.</summary>
    public static (int Row, int Col, int Right, int Wrong) EmptyCell(int skip = 0)
    {
        var i = -1;
        while (skip-- >= 0) i = Puzzle.IndexOf('0', i + 1);
        var right = Solution[i] - '0';
        return (i / 9, i % 9, right, right % 9 + 1);
    }
}
