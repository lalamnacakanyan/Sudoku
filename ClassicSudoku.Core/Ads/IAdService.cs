namespace ClassicSudoku.Core.Ads;

public enum RewardedAdStatus
{
    /// <summary>The SDK reported "user earned reward". The only status that may grant a hint.</summary>
    Earned,
    /// <summary>The ad was shown but closed before the reward was earned.</summary>
    ClosedEarly,
    /// <summary>No ad could be loaded in time (offline, no fill, no consent, SDK error).</summary>
    NotAvailable,
    /// <summary>An ad was loaded but failed to display.</summary>
    FailedToShow,
    /// <summary>Another ad is already being shown.</summary>
    Busy
}

/// <param name="ShowId">Unique per ad show; used to make the reward idempotent.</param>
public readonly record struct RewardedAdResult(RewardedAdStatus Status, Guid ShowId);

/// <summary>
/// Everything the game needs from ads. The MAUI app implements it on top of AdMob; core logic and
/// tests only see this interface.
/// </summary>
public interface IAdService
{
    /// <summary>Runs the UMP consent flow, then initializes ads and preloads. Safe to call repeatedly.</summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>True once consent has been resolved and ads may be requested.</summary>
    bool CanRequestAds { get; }

    bool IsRewardedReady { get; }
    void PreloadRewarded();

    /// <summary>
    /// Shows a rewarded ad (loading one first if needed, waiting at most <paramref name="loadTimeout"/>).
    /// Must be called only after the player explicitly opted in. Resolves exactly once per call.
    /// <paramref name="onRewardEarned"/> is invoked synchronously from the SDK reward callback (possibly more than
    /// once if the SDK repeats it; callers must be idempotent), BEFORE the ad is closed, so the reward can be
    /// persisted immediately.
    /// </summary>
    Task<RewardedAdResult> ShowRewardedAsync(TimeSpan loadTimeout, Action<Guid>? onRewardEarned = null,
        CancellationToken cancellationToken = default);

    bool IsInterstitialReady { get; }
    void PreloadInterstitial();
    /// <returns>true if an interstitial was actually shown and then closed.</returns>
    Task<bool> ShowInterstitialAsync();

    bool IsPrivacyOptionsRequired { get; }
    Task ShowPrivacyOptionsAsync();
}

/// <summary>Hook for a future "Remove ads" in-app purchase. Disabled for now.</summary>
public interface IAdEntitlement
{
    /// <summary>True when the player bought "Remove ads": no banners and no interstitials (rewarded stays opt-in).</summary>
    bool AdsRemoved { get; }
}

public interface IRemoveAdsPurchase
{
    /// <summary>False until the in-app product exists in Play Console and the feature is switched on.</summary>
    bool IsAvailable { get; }
    Task<bool> PurchaseAsync();
    Task<bool> RestoreAsync();
}

public sealed class NoAdsEntitlement : IAdEntitlement
{
    public bool AdsRemoved => false;
}

public sealed class DisabledRemoveAdsPurchase : IRemoveAdsPurchase
{
    public bool IsAvailable => false;
    public Task<bool> PurchaseAsync() => Task.FromResult(false);
    public Task<bool> RestoreAsync() => Task.FromResult(false);
}
