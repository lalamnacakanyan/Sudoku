using ClassicSudoku.Core.Ads;
using ClassicSudoku.Core.Logic;

namespace ClassicSudoku.Core.Hints;

public enum HintRequestStatus
{
    /// <summary>A hint was revealed on the board.</summary>
    Granted,
    /// <summary>The ad was closed before the reward: no hint.</summary>
    ClosedEarly,
    /// <summary>No ad available (offline / not loaded in time / no consent): no hint.</summary>
    AdUnavailable,
    /// <summary>Per-game hint limit reached or nothing left to reveal.</summary>
    NotAllowed,
    /// <summary>A request is already running (double tap, rotation, resume...).</summary>
    Busy
}

/// <summary>
/// Hints exist ONLY as a reward for an opted-in rewarded ad. The caller (UI) must have asked the player
/// first; this class never starts an ad on its own.
/// </summary>
public sealed class HintCoordinator
{
    public static readonly TimeSpan DefaultLoadTimeout = TimeSpan.FromSeconds(8);

    private readonly IAdService _ads;
    private readonly IHintLedger _ledger;
    private readonly AdFrequencyPolicy? _frequency;
    private int _busy;

    public HintCoordinator(IAdService ads, IHintLedger ledger, AdFrequencyPolicy? frequency = null)
    {
        _ads = ads;
        _ledger = ledger;
        _frequency = frequency;
    }

    public bool IsBusy => Volatile.Read(ref _busy) != 0;

    public async Task<HintRequestStatus> RequestHintAsync(GameEngine engine, TimeSpan? loadTimeout = null,
        CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _busy, 1) != 0) return HintRequestStatus.Busy;
        try
        {
            // Finish any hint earned earlier but not yet applied (e.g. app killed after the reward).
            RecoverPending(engine);

            if (!engine.CanReceiveHint) return HintRequestStatus.NotAllowed;

            var grantedByCallback = new HashSet<Guid>();

            var result = await _ads.ShowRewardedAsync(
                    loadTimeout ?? DefaultLoadTimeout,
                    showId =>
                    {
                        // SDK reward callback: persist the earned hint immediately (survives a kill during the ad).
                        if (_ledger.TryGrant(showId)) grantedByCallback.Add(showId);
                    },
                    cancellationToken)
                .ConfigureAwait(false);

            switch (result.Status)
            {
                case RewardedAdStatus.Earned:
                    _frequency?.RecordRewardedShown();
                    // Persist the earned reward first; only then touch the board.
                    if (!grantedByCallback.Contains(result.ShowId) && !_ledger.TryGrant(result.ShowId))
                        return HintRequestStatus.NotAllowed; // duplicate reward id
                    return Apply(engine, result.ShowId) ? HintRequestStatus.Granted : HintRequestStatus.NotAllowed;
                case RewardedAdStatus.ClosedEarly:
                    _frequency?.RecordRewardedShown();
                    return HintRequestStatus.ClosedEarly;
                case RewardedAdStatus.Busy:
                    return HintRequestStatus.Busy;
                default:
                    return HintRequestStatus.AdUnavailable;
            }
        }
        finally
        {
            Volatile.Write(ref _busy, 0);
            _ads.PreloadRewarded(); // keep the next ad ready
        }
    }

    /// <summary>Turns every pending (already earned) reward into a revealed cell. Returns how many were applied.</summary>
    public int RecoverPending(GameEngine engine)
    {
        var applied = 0;
        foreach (var id in _ledger.Pending.ToList())
        {
            if (engine.Session.AppliedHintRewards.Contains(id))
            {
                _ledger.Settle(id); // already on the board, only the ledger was stale
                continue;
            }

            if (!Apply(engine, id)) break; // cannot apply now (limit / game over): keep it pending
            applied++;
        }
        return applied;
    }

    private bool Apply(GameEngine engine, Guid rewardId)
    {
        if (engine.ApplyHint(rewardId) is null) return false;
        _ledger.Settle(rewardId);
        return true;
    }
}
