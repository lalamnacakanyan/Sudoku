using ClassicSudoku.Core.Ads;
using ClassicSudoku.Core.Hints;

namespace ClassicSudoku.Services.Persistence;

public sealed class FileHintLedgerStorage : IHintLedgerStorage
{
    private readonly JsonFileStore<HintLedgerState> _store = new("hint_ledger.json");
    public HintLedgerState Load() => _store.Load() ?? new HintLedgerState();
    public void Save(HintLedgerState state) => _store.Save(state);
}

public sealed class FileAdFrequencyStorage : IAdFrequencyStorage
{
    private readonly JsonFileStore<AdFrequencyState> _store = new("ad_frequency.json");
    public AdFrequencyState Load() => _store.Load() ?? new AdFrequencyState();
    public void Save(AdFrequencyState state) => _store.Save(state);
}
