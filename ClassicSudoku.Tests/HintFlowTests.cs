using ClassicSudoku.Core.Ads;
using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Core.Hints;
using ClassicSudoku.Core.Logic;
using Xunit;
using static ClassicSudoku.Tests.TestPuzzles;

namespace ClassicSudoku.Tests;

public class HintFlowTests
{
    private static (HintCoordinator Coord, FakeAdService Ads, InMemoryHintLedgerStorage Store, HintLedger Ledger) Setup()
    {
        var ads = new FakeAdService();
        var store = new InMemoryHintLedgerStorage();
        var ledger = new HintLedger(store);
        return (new HintCoordinator(ads, ledger), ads, store, ledger);
    }

    [Fact]
    public async Task Reward_callback_grants_exactly_one_hint()
    {
        var (coord, ads, _, ledger) = Setup();
        var e = NewEngine();
        Assert.Equal(HintRequestStatus.Granted, await coord.RequestHintAsync(e));
        Assert.Equal(1, e.Session.HintsUsed);
        Assert.Equal(1, ads.RewardedShown);
        Assert.False(ledger.HasPending);
        Assert.Equal(1, e.Session.Board.Cells.Cast<Core.Models.SudokuCell>().Count(c => c.IsHintFilled));
    }

    [Fact]
    public async Task Closing_the_ad_early_grants_nothing()
    {
        var (coord, ads, _, ledger) = Setup();
        ads.Script.Enqueue(RewardedAdStatus.ClosedEarly);
        var e = NewEngine();
        Assert.Equal(HintRequestStatus.ClosedEarly, await coord.RequestHintAsync(e));
        Assert.Equal(0, e.Session.HintsUsed);
        Assert.False(ledger.HasPending);
    }

    [Theory]
    [InlineData(RewardedAdStatus.NotAvailable)]
    [InlineData(RewardedAdStatus.FailedToShow)]
    public async Task Load_or_show_failure_grants_nothing(RewardedAdStatus failure)
    {
        var (coord, ads, _, ledger) = Setup();
        ads.Script.Enqueue(failure);
        var e = NewEngine();
        Assert.Equal(HintRequestStatus.AdUnavailable, await coord.RequestHintAsync(e));
        Assert.Equal(0, e.Session.HintsUsed);
        Assert.False(ledger.HasPending);
    }

    [Fact]
    public async Task A_repeated_callback_with_the_same_show_id_does_not_double_grant()
    {
        var (coord, ads, _, _) = Setup();
        var e = NewEngine();
        ads.FixedShowId = Guid.NewGuid();
        Assert.Equal(HintRequestStatus.Granted, await coord.RequestHintAsync(e));
        // SDK fires the same reward again (rotation, pause/resume during the ad ...)
        Assert.NotEqual(HintRequestStatus.Granted, await coord.RequestHintAsync(e));
        Assert.Equal(1, e.Session.HintsUsed);
    }

    [Fact]
    public async Task Engine_refuses_to_apply_the_same_reward_twice()
    {
        var e = NewEngine();
        var id = Guid.NewGuid();
        Assert.NotNull(e.ApplyHint(id));
        Assert.Null(e.ApplyHint(id));
        Assert.Equal(1, e.Session.HintsUsed);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Concurrent_requests_show_only_one_ad()
    {
        var gate = new TaskCompletionSource<RewardedAdResult>();
        var ads = new GatedAds(gate.Task);
        var coord = new HintCoordinator(ads, new HintLedger(new InMemoryHintLedgerStorage()));
        var e = NewEngine();

        var first = coord.RequestHintAsync(e);
        var second = await coord.RequestHintAsync(e);   // double tap while the ad is up
        Assert.Equal(HintRequestStatus.Busy, second);

        gate.SetResult(new RewardedAdResult(RewardedAdStatus.Earned, Guid.NewGuid()));
        Assert.Equal(HintRequestStatus.Granted, await first);
        Assert.Equal(1, ads.Shown);
        Assert.Equal(1, e.Session.HintsUsed);
    }

    [Fact]
    public async Task Per_game_hint_limit_is_enforced_without_showing_an_ad()
    {
        var (coord, ads, _, _) = Setup();
        var e = NewEngine();
        for (var i = 0; i < GameConstants.MaxHintsPerGame; i++)
            Assert.Equal(HintRequestStatus.Granted, await coord.RequestHintAsync(e));
        var shownBefore = ads.RewardedShown;
        Assert.Equal(HintRequestStatus.NotAllowed, await coord.RequestHintAsync(e));
        Assert.Equal(shownBefore, ads.RewardedShown);
    }

    [Fact]
    public async Task Next_ad_is_preloaded_after_every_request()
    {
        var (coord, ads, _, _) = Setup();
        await coord.RequestHintAsync(NewEngine());
        Assert.True(ads.PreloadRewardedCalls >= 1);
    }

    [Fact]
    public async Task Hint_survives_save_and_restore_and_a_kill_right_after_the_reward()
    {
        // Reward earned and persisted, but the process dies before the board is touched.
        var store = new InMemoryHintLedgerStorage();
        var rewardId = Guid.NewGuid();
        Assert.True(new HintLedger(store).TryGrant(rewardId));

        // New process: ledger reloaded from storage, game restored from its (older) snapshot.
        var before = NewEngine();
        var restored = GameEngine.Restore(before.CreateSnapshot());
        restored.Resume(); // restored games come back paused; pending hints apply once play resumes
        var ledger = new HintLedger(store);
        Assert.True(ledger.HasPending);

        var coord = new HintCoordinator(new FakeAdService(), ledger);
        Assert.Equal(1, coord.RecoverPending(restored));
        Assert.Equal(1, restored.Session.HintsUsed);
        Assert.False(ledger.HasPending);
        await Task.CompletedTask;
    }

    [Fact]
    public void Kill_after_the_board_was_saved_but_before_the_ledger_settled_does_not_apply_twice()
    {
        var store = new InMemoryHintLedgerStorage();
        var id = Guid.NewGuid();
        new HintLedger(store).TryGrant(id);

        var e = NewEngine();
        e.ApplyHint(id);                                 // applied and snapshotted ...
        var restored = GameEngine.Restore(e.CreateSnapshot());   // ... but ledger never settled
        restored.Resume();

        var ledger = new HintLedger(store);
        var coord = new HintCoordinator(new FakeAdService(), ledger);
        Assert.Equal(0, coord.RecoverPending(restored));
        Assert.Equal(1, restored.Session.HintsUsed);
        Assert.False(ledger.HasPending);
    }

    [Fact]
    public void Ledger_persists_the_grant_before_returning_and_rejects_duplicates()
    {
        var store = new InMemoryHintLedgerStorage();
        var ledger = new HintLedger(store);
        var id = Guid.NewGuid();
        Assert.True(ledger.TryGrant(id));
        Assert.Equal(1, store.SaveCount);
        Assert.False(ledger.TryGrant(id));
        ledger.Settle(id);
        Assert.False(ledger.TryGrant(id));               // settled ids stay blocked
        Assert.False(ledger.TryGrant(Guid.Empty));
        Assert.False(new HintLedger(store).HasPending);
    }

    [Fact]
    public void Ledger_caps_the_number_of_banked_hints()
    {
        var ledger = new HintLedger(new InMemoryHintLedgerStorage());
        for (var i = 0; i < GameConstants.MaxBankedHints; i++) Assert.True(ledger.TryGrant(Guid.NewGuid()));
        Assert.False(ledger.TryGrant(Guid.NewGuid()));
    }

    [Fact]
    public void Hint_prefers_the_selected_unsolved_cell_and_can_fix_a_wrong_entry()
    {
        var e = NewEngine();
        var (r, c, right, wrong) = EmptyCell();
        e.SelectCell(r, c);
        e.EnterNumber(wrong);
        Assert.Equal((r, c), e.ApplyHint());
        Assert.Equal(right, e.Session.Board.GetCell(r, c).Value);
    }

    [Fact]
    public void Hint_completing_the_board_wins_the_game()
    {
        var e = NewEngine();
        for (var i = 0; i < 81; i++)
        {
            if (Puzzle[i] == '0' && i != Puzzle.LastIndexOf('0')) { e.SelectCell(i / 9, i % 9); e.EnterNumber(Solution[i] - '0'); }
        }
        e.ApplyHint();
        Assert.Equal(GameStatus.Won, e.Session.Status);
    }

    [Fact]
    public void Hint_discards_stale_undo_entries_for_that_cell()
    {
        var e = NewEngine();
        var (r, c, _, wrong) = EmptyCell();
        e.SelectCell(r, c);
        e.EnterNumber(wrong);
        e.ApplyHint();
        Assert.False(e.Session.CanUndo);
    }

    private sealed class GatedAds : IAdService
    {
        private readonly Task<RewardedAdResult> _result;
        public int Shown { get; private set; }
        public GatedAds(Task<RewardedAdResult> r) => _result = r;
        public Task InitializeAsync(CancellationToken c = default) => Task.CompletedTask;
        public bool CanRequestAds => true;
        public bool IsRewardedReady => true;
        public void PreloadRewarded() { }
        public Task<RewardedAdResult> ShowRewardedAsync(TimeSpan t, Action<Guid>? cb = null, CancellationToken c = default) { Shown++; return _result; }
        public bool IsInterstitialReady => true;
        public void PreloadInterstitial() { }
        public Task<bool> ShowInterstitialAsync() => Task.FromResult(true);
        public bool IsPrivacyOptionsRequired => false;
        public Task ShowPrivacyOptionsAsync() => Task.CompletedTask;
    }
}

public class AdFrequencyPolicyTests
{
    private static (AdFrequencyPolicy P, FakeClock C) Make(AdFrequencyOptions? o = null)
    {
        var clock = new FakeClock();
        return (new AdFrequencyPolicy(clock, o), clock);
    }

    private static void Games(AdFrequencyPolicy p, int n) { for (var i = 0; i < n; i++) p.RecordGameFinished(); }

    [Fact]
    public void No_interstitial_before_the_third_finished_game()
    {
        var (p, _) = Make();
        Games(p, 2);
        Assert.False(p.ShouldShowInterstitial(false));
        Games(p, 1);
        Assert.True(p.ShouldShowInterstitial(false));
    }

    [Fact]
    public void After_showing_it_takes_three_more_games_and_the_cooldown()
    {
        var (p, clock) = Make();
        Games(p, 3);
        p.RecordInterstitialShown();
        Games(p, 2);
        clock.Advance(TimeSpan.FromMinutes(10));
        Assert.False(p.ShouldShowInterstitial(false));      // only 2 games since
        Games(p, 1);
        Assert.True(p.ShouldShowInterstitial(false));
    }

    [Fact]
    public void Cooldown_blocks_even_when_enough_games_were_played()
    {
        var (p, clock) = Make();
        Games(p, 3);
        p.RecordInterstitialShown();
        Games(p, 3);
        clock.Advance(TimeSpan.FromSeconds(179));
        Assert.False(p.ShouldShowInterstitial(false));
        clock.Advance(TimeSpan.FromSeconds(2));
        Assert.True(p.ShouldShowInterstitial(false));
    }

    [Fact]
    public void A_rewarded_ad_also_triggers_the_cooldown()
    {
        var (p, clock) = Make();
        Games(p, 5);
        p.RecordRewardedShown();
        Assert.False(p.ShouldShowInterstitial(false));
        clock.Advance(TimeSpan.FromMinutes(3));
        Assert.True(p.ShouldShowInterstitial(false));
    }

    [Fact]
    public void Never_when_ads_are_removed()
    {
        var (p, _) = Make();
        Games(p, 10);
        Assert.False(p.ShouldShowInterstitial(adsRemoved: true));
    }

    [Fact]
    public void State_is_persisted_between_instances()
    {
        var storage = new InMemoryAdFrequencyStorage();
        var clock = new FakeClock();
        var first = new AdFrequencyPolicy(clock, storage: storage);
        Games(first, 3);
        var second = new AdFrequencyPolicy(clock, storage: storage);
        Assert.True(second.ShouldShowInterstitial(false));
    }

    [Fact]
    public async Task Game_over_flow_with_fake_service_shows_at_most_one_interstitial_per_window()
    {
        var (p, clock) = Make();
        var ads = new FakeAdService();
        var shown = 0;
        for (var game = 1; game <= 9; game++)
        {
            p.RecordGameFinished();
            clock.Advance(TimeSpan.FromMinutes(4));
            if (p.ShouldShowInterstitial(false) && ads.IsInterstitialReady)
            {
                await ads.ShowInterstitialAsync();
                p.RecordInterstitialShown();
                shown++;
            }
        }
        Assert.Equal(3, shown);                // after games 3, 6 and 9
        Assert.Equal(3, ads.InterstitialShown);
    }

    [Fact]
    public void Remove_ads_hook_is_disabled_by_default()
    {
        Assert.False(new NoAdsEntitlement().AdsRemoved);
        Assert.False(new DisabledRemoveAdsPurchase().IsAvailable);
    }
}

public class HintKillDuringAdTests
{
    private sealed class DyingAds : IAdService
    {
        public Task InitializeAsync(CancellationToken c = default) => Task.CompletedTask;
        public bool CanRequestAds => true;
        public bool IsRewardedReady => true;
        public void PreloadRewarded() { }
        public Task<RewardedAdResult> ShowRewardedAsync(TimeSpan t, Action<Guid>? cb = null, CancellationToken c = default)
        {
            cb?.Invoke(Guid.NewGuid());                 // reward callback fires ...
            throw new OperationCanceledException();     // ... and the process dies before the ad is closed
        }
        public bool IsInterstitialReady => true;
        public void PreloadInterstitial() { }
        public Task<bool> ShowInterstitialAsync() => Task.FromResult(true);
        public bool IsPrivacyOptionsRequired => false;
        public Task ShowPrivacyOptionsAsync() => Task.CompletedTask;
    }

    [Fact]
    public async Task Reward_callback_is_persisted_even_if_the_app_dies_before_the_ad_closes()
    {
        var store = new InMemoryHintLedgerStorage();
        var coord = new HintCoordinator(new DyingAds(), new HintLedger(store));
        await Assert.ThrowsAsync<OperationCanceledException>(() => coord.RequestHintAsync(NewEngine()));

        // "restart": new ledger from the same storage, restored game
        var ledger = new HintLedger(store);
        Assert.True(ledger.HasPending);
        var restored = GameEngine.Restore(NewEngine().CreateSnapshot());
        Assert.Equal(1, new HintCoordinator(new FakeAdService(), ledger).RecoverPending(restored));
        Assert.Equal(1, restored.Session.HintsUsed);
    }

    [Fact]
    public async Task Repeated_sdk_callbacks_for_one_show_give_one_hint()
    {
        var ads = new FakeAdService { ExtraRewardCallbacks = 3 };
        var coord = new HintCoordinator(ads, new HintLedger(new InMemoryHintLedgerStorage()));
        var e = NewEngine();
        Assert.Equal(HintRequestStatus.Granted, await coord.RequestHintAsync(e));
        Assert.Equal(1, e.Session.HintsUsed);
    }
}
