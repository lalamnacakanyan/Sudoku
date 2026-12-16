using ClassicSudoku.Core.Constants;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Models;
using ClassicSudoku.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;

namespace ClassicSudoku.ViewModels;

public class DifficultyViewModel : Base.BaseViewModel
{
    private readonly IStatsService _statsService;
    private const int ExtremeUnlockWins = 1;
    private const string ExtremeLockedDescription = "Complete 1 expert game to unlock";
    private const string ExtremeUnlockedDescription = "22-24 givens - final test";

    // Levels are built once. Theme changes only patch colors — no re-allocation.
    private List<DifficultyLevelModel>? _allModels;

    private ObservableCollection<DifficultyLevelModel> _availableLevels = new();

    public ObservableCollection<DifficultyLevelModel> AvailableLevels
    {
        get => _availableLevels;
        set => SetProperty(ref _availableLevels, value);
    }

    private ObservableCollection<DifficultyLevelModel> _lockedLevels = new();

    public ObservableCollection<DifficultyLevelModel> LockedLevels
    {
        get => _lockedLevels;
        set => SetProperty(ref _lockedLevels, value);
    }

    private AsyncRelayCommand<DifficultyLevelModel?>? _selectLevelCommand;
    private AsyncRelayCommand? _goBackCommand;
    public IAsyncRelayCommand<DifficultyLevelModel?> SelectLevelCommand => _selectLevelCommand ??= new AsyncRelayCommand<DifficultyLevelModel?>(SelectLevel);
    public IAsyncRelayCommand GoBackCommand => _goBackCommand ??= new AsyncRelayCommand(GoBack);

    public DifficultyViewModel(IStatsService statsService)
    {
        _statsService = statsService;
        BuildLevels();   // allocate models exactly once
        SplitLevels();   // populate observable collections
    }

    // ── Theme ────────────────────────────────────────────────────────────────

    protected override void OnThemeChanged(bool isDark)
    {
        // Only patch the color properties — no new objects, no new collections.
        PatchColors(isDark);
        _ = LoadStatsAsync();
    }

    // ── Navigation ───────────────────────────────────────────────────────────

    public override async Task OnNavigatedToAsync(IDictionary<string, object>? query = null)
    {
        await base.OnNavigatedToAsync(query);
        await LoadStatsAsync();
    }

    // ── Level construction (once) ────────────────────────────────────────────

    private void BuildLevels()
    {
        var isDark = IsDarkMode;

        _allModels = new List<DifficultyLevelModel>
        {
            MakeLevel(
                name:        "Beginner",
                description: "46-50 givens - perfect to start",
                accent:      "#378ADD",
                bgDark:      "#1E2A3A", bgLight: "#E7EEF9",
                iconDark:    "#1A3050", iconLight: "#D8E4F8",
                badgeDark:   "#152030", badgeLight: "#D1DFF8",
                icon:        "ic_level_beginner.png",
                difficulty:  Difficulty.Beginner,
                isDark:      isDark),

            MakeLevel(
                name:        "Easy",
                description: "38-45 givens - relaxing pace",
                accent:      "#80C040",
                bgDark:      "#1A2E22", bgLight: "#EAF4E8",
                iconDark:    "#1A2E15", iconLight: "#DBEFD6",
                badgeDark:   "#162210", badgeLight: "#D4EACD",
                icon:        "ic_level_easy.png",
                difficulty:  Difficulty.Easy,
                isDark:      isDark),

            MakeLevel(
                name:        "Medium",
                description: "32-37 givens - think ahead",
                accent:      "#EFAE27",
                bgDark:      "#2A2218", bgLight: "#FBF2DF",
                iconDark:    "#2A1E0A", iconLight: "#F6E7BE",
                badgeDark:   "#221808", badgeLight: "#F1DCAC",
                icon:        "ic_level_medium.png",
                difficulty:  Difficulty.Medium,
                isDark:      isDark),

            MakeLevel(
                name:        "Hard",
                description: "28-31 givens - real challenge",
                accent:      "#E24B4A",
                bgDark:      "#2A1E1E", bgLight: "#F9E9E9",
                iconDark:    "#2A1010", iconLight: "#F3D3D3",
                badgeDark:   "#220C0C", badgeLight: "#EEC4C4",
                icon:        "ic_level_hard.png",
                difficulty:  Difficulty.Hard,
                isDark:      isDark),

            MakeLevel(
                name:        "Expert",
                description: "25-27 givens - logic master",
                accent:      "#9D96EE",
                bgDark:      "#22182A", bgLight: "#EFEAFC",
                iconDark:    "#1E1030", iconLight: "#EFEAFC",
                badgeDark:   "#180C28", badgeLight: "#D9CDF7",
                icon:        "ic_level_expert.png",
                difficulty:  Difficulty.Expert,
                isDark:      isDark),

            // Locked — fixed dark palette regardless of theme
            MakeLevel(
                name:        "Extreme",
                description: ExtremeLockedDescription,
                accent:      "#6F64D3",
                bgDark:      "#1A1626", bgLight: "#F1EDFF",
                iconDark:    "#1B1530", iconLight: "#E8E0FF",
                badgeDark:   "#150F26", badgeLight: "#D9CFF7",
                icon:        "ic_level_expert.png",
                difficulty:  Difficulty.Extreme,
                isDark:      isDark,
                isLocked:    true),
        };
    }

    private static DifficultyLevelModel MakeLevel(
        string name, string description,
        string accent,
        string bgDark,   string bgLight,
        string iconDark, string iconLight,
        string badgeDark, string badgeLight,
        string icon,
        Difficulty difficulty,
        bool isDark,
        bool isLocked = false) => new()
  
    {
        Name         = name,
        Description  = description,
        AccentColor  = accent,
        BgColor      = isDark ? bgDark   : bgLight,
        IconBgColor  = isDark ? iconDark : iconLight,
        BadgeBgColor = isDark ? badgeDark : badgeLight,
        IconSource   = icon,
        Badge        = string.Empty,
        Difficulty   = difficulty,
        MaxScore     = CalculateMaxScore(difficulty),
        IsLocked     = false,

        // Store palette so PatchColors can swap without rebuilding
        BgDark     = bgDark,    BgLight    = bgLight,
        IconDark   = iconDark,  IconLight  = iconLight,
        BadgeDark  = badgeDark, BadgeLight = badgeLight
    };

    private void SplitLevels()
    {
        AvailableLevels = new ObservableCollection<DifficultyLevelModel>(
            _allModels!.Where(l => !l.IsLocked));

        LockedLevels = new ObservableCollection<DifficultyLevelModel>(
            _allModels!.Where(l => l.IsLocked));
    }

    // ── Theme color patch (O(n), no allocation) ──────────────────────────────

    private void PatchColors(bool isDark)
    {
        foreach (var level in AvailableLevels)
        {
            level.BgColor      = isDark ? level.BgDark     : level.BgLight;
            level.IconBgColor  = isDark ? level.IconDark   : level.IconLight;
            level.BadgeBgColor = isDark ? level.BadgeDark  : level.BadgeLight;
        }
        // LockedLevels use fixed colors — nothing to patch.
    }

    // ── Stats (parallel) ─────────────────────────────────────────────────────

    private async Task LoadStatsAsync()
    {
        await UpdateExtremeLockStateAsync().ConfigureAwait(false);

        // Fire all stats requests in parallel instead of one-by-one.
        var tasks = AvailableLevels
            .Where(l => l.Difficulty is Difficulty)
            .Select(level => LoadStatForLevelAsync(level));

        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    private async Task UpdateExtremeLockStateAsync()
    {
        if (_allModels is null)
        {
            return;
        }

        var extreme = _allModels.FirstOrDefault(l => l.Difficulty == Difficulty.Extreme);
        if (extreme is null)
        {
            return;
        }

        var expertStats = await _statsService.GetStatsAsync(Difficulty.Expert).ConfigureAwait(false);
        var shouldUnlock = expertStats.GamesWon >= ExtremeUnlockWins;
        var isUnlocked = !extreme.IsLocked;
        if (shouldUnlock == isUnlocked)
        {
            return;
        }

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            extreme.IsLocked = !shouldUnlock;
            extreme.Description = shouldUnlock ? ExtremeUnlockedDescription : ExtremeLockedDescription;
            SplitLevels();
            if (shouldUnlock)
            {
                PatchColors(IsDarkMode);
            }
        });
    }

    private async Task LoadStatForLevelAsync(DifficultyLevelModel level)
    {
        if (level.Difficulty is not Difficulty difficulty)
            return;

        var stats = await _statsService.GetStatsAsync(difficulty).ConfigureAwait(false);

        // Marshal property updates back to the UI thread.
        var targetTime = GetTargetTimeSeconds(difficulty);
        var progress   = CalculateProgress(stats.BestScore, level.MaxScore, stats.BestTimeSeconds, targetTime);
        var stars      = CalculateStarsByProgress(progress);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            level.BestScore = stats.BestScore;
            level.Progress  = progress;
            level.Stars     = stars;
            level.Badge     = stars > 0 ? $"Lv {stars}" : string.Empty;
        });
    }

    // ── Calculation helpers ───────────────────────────────────────────────────

    private static double CalculateProgress(
        int bestScore, int maxScore, int bestTimeSeconds, int targetTimeSeconds)
    {
        if (maxScore <= 0 || targetTimeSeconds <= 0)
            return 0d;

        var scoreProgress = Math.Clamp((double)bestScore / maxScore, 0d, 1d);
        var timeProgress  = bestTimeSeconds > 0
            ? Math.Clamp((double)targetTimeSeconds / bestTimeSeconds, 0d, 1d)
            : 0d;

        return (scoreProgress * 0.70) + (timeProgress * 0.30);
    }

    private static int CalculateStarsByProgress(double progress) => progress switch
    {
        < 0.20 => 0,
        < 0.40 => 1,
        < 0.60 => 2,
        < 0.75 => 3,
        < 0.90 => 4,
        _      => 5
    };

    private static int CalculateMaxScore(Difficulty difficulty)
    {
        var range        = GameConstants.GivenCellRangeByDifficulty[difficulty];
        var given        = (range.Min + range.Max) / 2; // typical number of givens for the level
        var fillable     = Math.Max(0, 81 - given);
        var scorePerCell = GameConstants.ScorePerCorrectCellByDifficulty[difficulty];
        return fillable * scorePerCell;
    }

    private static int GetTargetTimeSeconds(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Beginner => 4  * 60,
        Difficulty.Easy     => 6  * 60,
        Difficulty.Medium   => 9  * 60,
        Difficulty.Hard     => 13 * 60,
        Difficulty.Expert   => 18 * 60,
        Difficulty.Extreme  => 24 * 60,
        _                   => 0
    };

    // ── Commands ─────────────────────────────────────────────────────────────

    private async Task SelectLevel(DifficultyLevelModel? level)
    {
        if (level is null || level.IsLocked)
            return;

        var name = Uri.EscapeDataString(level.Name);
        await Shell.Current.GoToAsync($"{nameof(Views.GamePage)}?difficulty={name}");
    }

    private Task GoBack() => Shell.Current.GoToAsync("..");
}
