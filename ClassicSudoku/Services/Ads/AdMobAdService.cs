using ClassicSudoku.Core.Ads;
using Microsoft.Extensions.Logging;
using Plugin.AdMob;
using Plugin.AdMob.Services;

namespace ClassicSudoku.Services.Ads;

/// <summary>
/// IAdService on top of Plugin.AdMob (Google Mobile Ads + UMP). Ads are never requested before the UMP
/// consent flow says <c>CanRequestAds</c>. Every rewarded show resolves exactly once.
/// </summary>
public sealed class AdMobAdService : IAdService
{
    private static readonly TimeSpan ConsentWait = TimeSpan.FromMinutes(2);

    private readonly IAdConsentService _consent;
    private readonly IRewardedAdService _rewardedService;
    private readonly IInterstitialAdService _interstitialService;
    private readonly ILogger<AdMobAdService> _log;
    private readonly object _gate = new();

    private Task? _initTask;
    private IRewardedAd? _rewarded;
    private TaskCompletionSource<bool>? _rewardedLoad;
    private IInterstitialAd? _interstitial;
    private TaskCompletionSource<bool>? _interstitialLoad;
    private int _showing; // 0 = idle, 1 = a full-screen ad is on screen

    public AdMobAdService(IAdConsentService consent, IRewardedAdService rewardedService,
        IInterstitialAdService interstitialService, ILogger<AdMobAdService> log)
    {
        _consent = consent;
        _rewardedService = rewardedService;
        _interstitialService = interstitialService;
        _log = log;
    }

    private static bool Online => Connectivity.Current.NetworkAccess == NetworkAccess.Internet;

    // ── consent ──────────────────────────────────────────────────────────────

    public bool CanRequestAds
    {
        get
        {
            try { return _consent.CanRequestAds(); }
            catch (Exception ex) { _log.LogWarning(ex, "CanRequestAds failed"); return false; }
        }
    }

    public bool IsPrivacyOptionsRequired
    {
        get
        {
            try { return _consent.IsPrivacyOptionsRequired(); }
            catch { return false; }
        }
    }

    public Task ShowPrivacyOptionsAsync()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            try { _consent.ShowPrivacyOptionsForm(); }
            catch (Exception ex) { _log.LogWarning(ex, "Privacy options form failed"); }
        });
        return Task.CompletedTask;
    }

    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate) { return _initTask ??= RunConsentFlowAsync(); }
    }

    private async Task RunConsentFlowAsync()
    {
        var resolved = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Check(object? s, EventArgs e) { if (CanRequestAds) resolved.TrySetResult(true); }
        void Fail(object? s, object e) { _log.LogInformation("UMP consent step failed: {Error}", e); if (CanRequestAds) resolved.TrySetResult(true); }

        _consent.OnConsentInfoUpdated += (s, e) => Check(s, EventArgs.Empty);
        _consent.OnConsentFormDismissed += Check;
        _consent.OnConsentInfoFailedToUpdate += (s, e) => Fail(s, e);
        _consent.OnConsentFormError += (s, e) => Fail(s, e);

        // UMP: refresh consent info and show the form if required (EEA / UK / other regulated regions).
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            try { _consent.LoadAndShowConsentFormIfRequired(); }
            catch (Exception ex) { _log.LogWarning(ex, "UMP flow failed to start"); }
        });

        if (CanRequestAds) resolved.TrySetResult(true);
        await Task.WhenAny(resolved.Task, Task.Delay(ConsentWait));

        if (CanRequestAds)
        {
            PreloadRewarded();
            PreloadInterstitial();
        }
    }

    // ── rewarded ─────────────────────────────────────────────────────────────

    public bool IsRewardedReady => _rewarded?.IsLoaded == true;

    public void PreloadRewarded() => _ = EnsureRewardedLoadedAsync(TimeSpan.Zero, CancellationToken.None);

    private async Task<bool> EnsureRewardedLoadedAsync(TimeSpan timeout, CancellationToken ct)
    {
        if (IsRewardedReady) return true;
        if (!CanRequestAds || !Online) return false;

        Task<bool> loading;
        lock (_gate)
        {
            if (_rewardedLoad is null || _rewardedLoad.Task.IsCompleted)
            {
                var tcs = _rewardedLoad = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                var ad = _rewardedService.CreateAd(AdIds.Rewarded);
                _rewarded = ad;
                ad.OnAdLoaded += (_, _) => tcs.TrySetResult(true);
                ad.OnAdFailedToLoad += (_, e) =>
                {
                    _log.LogInformation("Rewarded failed to load: {Message}", e?.Message);
                    lock (_gate) { if (ReferenceEquals(_rewarded, ad)) _rewarded = null; }
                    tcs.TrySetResult(false);
                };
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    try { ad.Load(); }
                    catch (Exception ex) { _log.LogWarning(ex, "Rewarded load threw"); tcs.TrySetResult(false); }
                });
            }
            loading = _rewardedLoad.Task;
        }

        if (timeout <= TimeSpan.Zero) return false; // background preload: do not wait
        try { return await loading.WaitAsync(timeout, ct).ConfigureAwait(false) && IsRewardedReady; }
        catch (TimeoutException) { return false; }
    }

    public async Task<RewardedAdResult> ShowRewardedAsync(TimeSpan loadTimeout, Action<Guid>? onRewardEarned = null,
        CancellationToken cancellationToken = default)
    {
        var showId = Guid.NewGuid();
        if (Interlocked.Exchange(ref _showing, 1) != 0) return new(RewardedAdStatus.Busy, showId);

        IRewardedAd? ad = null;
        var earned = false;
        var done = new TaskCompletionSource<RewardedAdStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler<RewardItem>? onEarned = null;
        EventHandler? onDismissed = null;
        EventHandler<IAdError>? onFailed = null;

        try
        {
            if (!await EnsureRewardedLoadedAsync(loadTimeout, cancellationToken).ConfigureAwait(false))
                return new(RewardedAdStatus.NotAvailable, showId);

            lock (_gate) { ad = _rewarded; _rewarded = null; }
            if (ad is null || !ad.IsLoaded) return new(RewardedAdStatus.NotAvailable, showId);

            // One reward per show: later callbacks of the same show are ignored.
            onEarned = (_, _) =>
            {
                if (earned) return;
                earned = true;
                try { onRewardEarned?.Invoke(showId); }
                catch (Exception ex) { _log.LogError(ex, "Reward callback failed"); }
            };
            onDismissed = (_, _) => done.TrySetResult(earned ? RewardedAdStatus.Earned : RewardedAdStatus.ClosedEarly);
            onFailed = (_, e) => { _log.LogInformation("Rewarded failed to show: {Message}", e?.Message); done.TrySetResult(RewardedAdStatus.FailedToShow); };

            ad.OnUserEarnedReward += onEarned;
            ad.OnAdDismissed += onDismissed;
            ad.OnAdFailedToShow += onFailed;

            await MainThread.InvokeOnMainThreadAsync(() => ad.Show());
            var status = await done.Task.ConfigureAwait(false);

            if (status == RewardedAdStatus.ClosedEarly)
            {
                // The SDK can deliver the reward callback a moment after the dismiss event.
                await Task.Delay(300).ConfigureAwait(false);
                if (earned) status = RewardedAdStatus.Earned;
            }

            return new(status, showId);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Rewarded show failed");
            return new(earned ? RewardedAdStatus.Earned : RewardedAdStatus.FailedToShow, showId);
        }
        finally
        {
            if (ad is not null)
            {
                if (onEarned is not null) ad.OnUserEarnedReward -= onEarned;
                if (onDismissed is not null) ad.OnAdDismissed -= onDismissed;
                if (onFailed is not null) ad.OnAdFailedToShow -= onFailed;
            }
            Volatile.Write(ref _showing, 0);
            PreloadRewarded(); // next ad, right away
        }
    }

    // ── interstitial ─────────────────────────────────────────────────────────

    public bool IsInterstitialReady => _interstitial?.IsLoaded == true;

    public void PreloadInterstitial()
    {
        if (IsInterstitialReady || !CanRequestAds || !Online) return;
        lock (_gate)
        {
            if (_interstitialLoad is not null && !_interstitialLoad.Task.IsCompleted) return;
            var tcs = _interstitialLoad = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var ad = _interstitialService.CreateAd(AdIds.Interstitial);
            _interstitial = ad;
            ad.OnAdLoaded += (_, _) => tcs.TrySetResult(true);
            ad.OnAdFailedToLoad += (_, e) =>
            {
                _log.LogInformation("Interstitial failed to load: {Message}", e?.Message);
                lock (_gate) { if (ReferenceEquals(_interstitial, ad)) _interstitial = null; }
                tcs.TrySetResult(false);
            };
            MainThread.BeginInvokeOnMainThread(() =>
            {
                try { ad.Load(); }
                catch (Exception ex) { _log.LogWarning(ex, "Interstitial load threw"); tcs.TrySetResult(false); }
            });
        }
    }

    public async Task<bool> ShowInterstitialAsync()
    {
        if (!CanRequestAds || !IsInterstitialReady) { PreloadInterstitial(); return false; }
        if (Interlocked.Exchange(ref _showing, 1) != 0) return false;

        IInterstitialAd? ad;
        lock (_gate) { ad = _interstitial; _interstitial = null; }
        if (ad is null) { Volatile.Write(ref _showing, 0); return false; }

        var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler onDismissed = (_, _) => done.TrySetResult(true);
        EventHandler<IAdError> onFailed = (_, _) => done.TrySetResult(false);
        ad.OnAdDismissed += onDismissed;
        ad.OnAdFailedToShow += onFailed;
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() => ad.Show());
            return await done.Task.ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Interstitial show failed");
            return false;
        }
        finally
        {
            ad.OnAdDismissed -= onDismissed;
            ad.OnAdFailedToShow -= onFailed;
            Volatile.Write(ref _showing, 0);
            PreloadInterstitial();
        }
    }
}

/// <summary>Fallback used on platforms without ads (Windows / Mac Catalyst): everything is "not available".</summary>
public sealed class NoOpAdService : IAdService
{
    public Task InitializeAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public bool CanRequestAds => false;
    public bool IsRewardedReady => false;
    public void PreloadRewarded() { }
    public Task<RewardedAdResult> ShowRewardedAsync(TimeSpan loadTimeout, Action<Guid>? onRewardEarned = null,
        CancellationToken cancellationToken = default) => Task.FromResult(new RewardedAdResult(RewardedAdStatus.NotAvailable, Guid.NewGuid()));
    public bool IsInterstitialReady => false;
    public void PreloadInterstitial() { }
    public Task<bool> ShowInterstitialAsync() => Task.FromResult(false);
    public bool IsPrivacyOptionsRequired => false;
    public Task ShowPrivacyOptionsAsync() => Task.CompletedTask;
}
