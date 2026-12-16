using ClassicSudoku.Core.Constants;

namespace ClassicSudoku.Core.Hints;

public sealed class HintLedgerState
{
    /// <summary>Rewards earned (SDK confirmed) that have not yet been turned into a hint on the board.</summary>
    public List<Guid> Pending { get; set; } = new();
    /// <summary>Recently settled reward ids, kept so a repeated callback cannot be granted twice.</summary>
    public List<Guid> Settled { get; set; } = new();
}

public interface IHintLedgerStorage
{
    HintLedgerState Load();
    void Save(HintLedgerState state);
}

public sealed class InMemoryHintLedgerStorage : IHintLedgerStorage
{
    private HintLedgerState _state = new();
    public int SaveCount { get; private set; }
    public HintLedgerState Load() => new() { Pending = _state.Pending.ToList(), Settled = _state.Settled.ToList() };
    public void Save(HintLedgerState state)
    {
        _state = new HintLedgerState { Pending = state.Pending.ToList(), Settled = state.Settled.ToList() };
        SaveCount++;
    }
}

/// <summary>Counts earned-but-unused hints ("pending hints") and guarantees one grant per reward id.</summary>
public interface IHintLedger
{
    IReadOnlyList<Guid> Pending { get; }
    bool HasPending { get; }
    /// <summary>Records an earned reward and persists it BEFORE returning. False for duplicates or a full bank.</summary>
    bool TryGrant(Guid rewardId);
    /// <summary>Marks a pending reward as used on the board (or found already applied) and persists.</summary>
    void Settle(Guid rewardId);
}

public sealed class HintLedger : IHintLedger
{
    private const int MaxSettledRemembered = 64;
    private readonly IHintLedgerStorage _storage;
    private readonly HintLedgerState _state;

    public HintLedger(IHintLedgerStorage storage)
    {
        _storage = storage;
        _state = storage.Load();
    }

    public IReadOnlyList<Guid> Pending => _state.Pending;
    public bool HasPending => _state.Pending.Count > 0;

    public bool TryGrant(Guid rewardId)
    {
        if (rewardId == Guid.Empty) return false;
        if (_state.Pending.Contains(rewardId) || _state.Settled.Contains(rewardId)) return false;
        if (_state.Pending.Count >= GameConstants.MaxBankedHints) return false;
        _state.Pending.Add(rewardId);
        _storage.Save(_state);
        return true;
    }

    public void Settle(Guid rewardId)
    {
        if (!_state.Pending.Remove(rewardId)) return;
        _state.Settled.Add(rewardId);
        if (_state.Settled.Count > MaxSettledRemembered) _state.Settled.RemoveAt(0);
        _storage.Save(_state);
    }
}
