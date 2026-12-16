namespace ClassicSudoku.Core.Ads;

public interface IClock { DateTimeOffset UtcNow { get; } }
public sealed class SystemClock : IClock { public DateTimeOffset UtcNow => DateTimeOffset.UtcNow; }

public sealed class AdFrequencyOptions
{
    /// <summary>Finished games (win or loss) before the very first interstitial may show.</summary>
    public int GamesBeforeFirstInterstitial { get; init; } = 3;
    /// <summary>Finished games required between two interstitials.</summary>
    public int GamesBetweenInterstitials { get; init; } = 3;
    /// <summary>Minimum time since ANY full-screen ad (interstitial or rewarded).</summary>
    public TimeSpan MinInterval { get; init; } = TimeSpan.FromMinutes(3);
}

public sealed class AdFrequencyState
{
    public int TotalGamesFinished { get; set; }
    public int GamesSinceLastInterstitial { get; set; }
    public bool InterstitialEverShown { get; set; }
    public DateTimeOffset? LastFullScreenAdAt { get; set; }
}

public interface IAdFrequencyStorage
{
    AdFrequencyState Load();
    void Save(AdFrequencyState state);
}

public sealed class InMemoryAdFrequencyStorage : IAdFrequencyStorage
{
    private AdFrequencyState _state = new();
    public AdFrequencyState Load() => new()
    {
        TotalGamesFinished = _state.TotalGamesFinished,
        GamesSinceLastInterstitial = _state.GamesSinceLastInterstitial,
        InterstitialEverShown = _state.InterstitialEverShown,
        LastFullScreenAdAt = _state.LastFullScreenAdAt
    };
    public void Save(AdFrequencyState state) => _state = state;
}

/// <summary>
/// Decides when an interstitial may be shown. It is evaluated only at the natural break after a game
/// ends - never during play, never at app start, never while a hint is being requested.
/// </summary>
public sealed class AdFrequencyPolicy
{
    private readonly IClock _clock;
    private readonly AdFrequencyOptions _options;
    private readonly IAdFrequencyStorage _storage;
    private readonly AdFrequencyState _state;

    public AdFrequencyPolicy(IClock clock, AdFrequencyOptions? options = null, IAdFrequencyStorage? storage = null)
    {
        _clock = clock;
        _options = options ?? new AdFrequencyOptions();
        _storage = storage ?? new InMemoryAdFrequencyStorage();
        _state = _storage.Load();
    }

    public void RecordGameFinished()
    {
        _state.TotalGamesFinished++;
        _state.GamesSinceLastInterstitial++;
        _storage.Save(_state);
    }

    /// <summary>Rewarded ads count as full-screen ads for the cooldown (no interstitial right after one).</summary>
    public void RecordRewardedShown()
    {
        _state.LastFullScreenAdAt = _clock.UtcNow;
        _storage.Save(_state);
    }

    public void RecordInterstitialShown()
    {
        _state.InterstitialEverShown = true;
        _state.GamesSinceLastInterstitial = 0;
        _state.LastFullScreenAdAt = _clock.UtcNow;
        _storage.Save(_state);
    }

    public bool ShouldShowInterstitial(bool adsRemoved)
    {
        if (adsRemoved) return false;

        var gamesNeeded = _state.InterstitialEverShown ? _options.GamesBetweenInterstitials : _options.GamesBeforeFirstInterstitial;
        var games = _state.InterstitialEverShown ? _state.GamesSinceLastInterstitial : _state.TotalGamesFinished;
        if (games < gamesNeeded) return false;

        if (_state.LastFullScreenAdAt is { } last && _clock.UtcNow - last < _options.MinInterval) return false;
        return true;
    }
}
