using ClassicSudoku.Core.Enums;
using ClassicSudoku.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClassicSudoku.ViewModels;

public class StatsViewModel : Base.BaseViewModel
{

    // Commands (explicit, no source generators)
    private AsyncRelayCommand<string?>? _selectDifficultyCommand;
    private AsyncRelayCommand? _goBackCommand;
    private AsyncRelayCommand? _shareCommand;
    public IAsyncRelayCommand<string?> SelectDifficultyCommand => _selectDifficultyCommand ??= new AsyncRelayCommand<string?>(SelectDifficulty);
    public IAsyncRelayCommand GoBackCommand => _goBackCommand ??= new AsyncRelayCommand(GoBack);
    public IAsyncRelayCommand ShareCommand => _shareCommand ??= new AsyncRelayCommand(Share);

    private readonly IStatsService _statsService;

    private string _selectedDifficulty = "beginner";
    public string SelectedDifficulty
    {
        get => _selectedDifficulty;
        set => SetProperty(ref _selectedDifficulty, value);
    }

    private int _gamesWon;
    public int GamesWon
    {
        get => _gamesWon;
        set => SetProperty(ref _gamesWon, value);
    }
    private int _perfectWins;
    public int PerfectWins
    {
        get => _perfectWins;
        set => SetProperty(ref _perfectWins, value);
    }
    private string _winRateText = "Win rate 0%";
    public string WinRateText
    {
        get => _winRateText;
        set => SetProperty(ref _winRateText, value);
    }
    private string _bestTimeText = "--:--";
    public string BestTimeText
    {
        get => _bestTimeText;
        set => SetProperty(ref _bestTimeText, value);
    }
    private int _bestScore;
    public int BestScore
    {
        get => _bestScore;
        set => SetProperty(ref _bestScore, value);
    }
    private int _bestStreak;
    public int BestStreak
    {
        get => _bestStreak;
        set => SetProperty(ref _bestStreak, value);
    }
    private int _currentStreak;
    public int CurrentStreak
    {
        get => _currentStreak;
        set => SetProperty(ref _currentStreak, value);
    }

    private string _begTabBg = "#1A2D42";
    public string BegTabBg
    {
        get => _begTabBg;
        set => SetProperty(ref _begTabBg, value);
    }
    private string _begTabBorder = "#3A6A9A";
    public string BegTabBorder
    {
        get => _begTabBorder;
        set => SetProperty(ref _begTabBorder, value);
    }
    private string _begTabColor = "#7EC4F8";
    public string BegTabColor
    {
        get => _begTabColor;
        set => SetProperty(ref _begTabColor, value);
    }
    private FontAttributes _begFontAttr = FontAttributes.Bold;
    public FontAttributes BegFontAttr
    {
        get => _begFontAttr;
        set => SetProperty(ref _begFontAttr, value);
    }

    private string _easyTabBg = "#26263E";
    public string EasyTabBg
    {
        get => _easyTabBg;
        set => SetProperty(ref _easyTabBg, value);
    }
    private string _easyTabBorder = "#3A3A58";
    public string EasyTabBorder
    {
        get => _easyTabBorder;
        set => SetProperty(ref _easyTabBorder, value);
    }
    private string _easyTabColor = "#8888AA";
    public string EasyTabColor
    {
        get => _easyTabColor;
        set => SetProperty(ref _easyTabColor, value);
    }
    private FontAttributes _easyFontAttr = FontAttributes.None;
    public FontAttributes EasyFontAttr
    {
        get => _easyFontAttr;
        set => SetProperty(ref _easyFontAttr, value);
    }

    private string _medTabBg = "#26263E";
    public string MedTabBg
    {
        get => _medTabBg;
        set => SetProperty(ref _medTabBg, value);
    }
    private string _medTabBorder = "#3A3A58";
    public string MedTabBorder
    {
        get => _medTabBorder;
        set => SetProperty(ref _medTabBorder, value);
    }
    private string _medTabColor = "#8888AA";
    public string MedTabColor
    {
        get => _medTabColor;
        set => SetProperty(ref _medTabColor, value);
    }
    private FontAttributes _medFontAttr = FontAttributes.None;
    public FontAttributes MedFontAttr
    {
        get => _medFontAttr;
        set => SetProperty(ref _medFontAttr, value);
    }

    private string _hardTabBg = "#26263E";
    public string HardTabBg
    {
        get => _hardTabBg;
        set => SetProperty(ref _hardTabBg, value);
    }
    private string _hardTabBorder = "#3A3A58";
    public string HardTabBorder
    {
        get => _hardTabBorder;
        set => SetProperty(ref _hardTabBorder, value);
    }
    private string _hardTabColor = "#8888AA";
    public string HardTabColor
    {
        get => _hardTabColor;
        set => SetProperty(ref _hardTabColor, value);
    }
    private FontAttributes _hardFontAttr = FontAttributes.None;
    public FontAttributes HardFontAttr
    {
        get => _hardFontAttr;
        set => SetProperty(ref _hardFontAttr, value);
    }

    private string _expTabBg = "#26263E";
    public string ExpTabBg
    {
        get => _expTabBg;
        set => SetProperty(ref _expTabBg, value);
    }
    private string _expTabBorder = "#3A3A58";
    public string ExpTabBorder
    {
        get => _expTabBorder;
        set => SetProperty(ref _expTabBorder, value);
    }
    private string _expTabColor = "#8888AA";
    public string ExpTabColor
    {
        get => _expTabColor;
        set => SetProperty(ref _expTabColor, value);
    }
    private FontAttributes _expFontAttr = FontAttributes.None;
    public FontAttributes ExpFontAttr
    {
        get => _expFontAttr;
        set => SetProperty(ref _expFontAttr, value);
    }

    private string _extTabBg = "#26263E";
    public string ExtTabBg
    {
        get => _extTabBg;
        set => SetProperty(ref _extTabBg, value);
    }
    private string _extTabBorder = "#3A3A58";
    public string ExtTabBorder
    {
        get => _extTabBorder;
        set => SetProperty(ref _extTabBorder, value);
    }
    private string _extTabColor = "#8888AA";
    public string ExtTabColor
    {
        get => _extTabColor;
        set => SetProperty(ref _extTabColor, value);
    }
    private FontAttributes _extFontAttr = FontAttributes.None;
    public FontAttributes ExtFontAttr
    {
        get => _extFontAttr;
        set => SetProperty(ref _extFontAttr, value);
    }

    public StatsViewModel(IStatsService statsService)
    {
        _statsService = statsService;
    }

    protected override void OnThemeChanged(bool isDark)
    {
        UpdateTabStyles(SelectedDifficulty);
    }

    public override async Task OnNavigatedToAsync(IDictionary<string, object>? query = null)
    {
        await base.OnNavigatedToAsync(query);
        UpdateTabStyles(SelectedDifficulty);
        await LoadStatsAsync(SelectedDifficulty);
    }

    private async Task SelectDifficulty(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        var normalized = key.Trim().ToLowerInvariant();
        if (!GetLevelColors().ContainsKey(normalized))
        {
            return;
        }

        if (SelectedDifficulty == normalized)
        {
            return;
        }

        SelectedDifficulty = normalized;
        UpdateTabStyles(normalized);
        await LoadStatsAsync(normalized);
    }

    private Task GoBack()
    {
        return Shell.Current.GoToAsync("//home");
    }

    private async Task Share()
    {
        var text =
            $"🎮 My Sudoku Stats — {SelectedDifficulty}\n\n" +
            $"🏆 Wins:          {GamesWon}\n" +
            $"⭐ Perfect wins:  {PerfectWins}\n" +
            $"⏱ Best time:     {BestTimeText}\n" +
            $"🎯 Best score:   {BestScore}\n" +
            $"🔥 Best streak:  {BestStreak}\n\n" +
            $"Played with Sudoku Realm 🧩";

        await Microsoft.Maui.ApplicationModel.DataTransfer.Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = "My Sudoku Stats",
            Text = text
        });
    }

    private void UpdateTabStyles(string activeKey)
    {
        var (inactiveBg, inactiveBorder, inactiveText) = GetInactiveTabColors();
        var levelColors = GetLevelColors();

        BegTabBg = inactiveBg;
        BegTabBorder = inactiveBorder;
        BegTabColor = inactiveText;
        BegFontAttr = FontAttributes.None;

        EasyTabBg = inactiveBg;
        EasyTabBorder = inactiveBorder;
        EasyTabColor = inactiveText;
        EasyFontAttr = FontAttributes.None;

        MedTabBg = inactiveBg;
        MedTabBorder = inactiveBorder;
        MedTabColor = inactiveText;
        MedFontAttr = FontAttributes.None;

        HardTabBg = inactiveBg;
        HardTabBorder = inactiveBorder;
        HardTabColor = inactiveText;
        HardFontAttr = FontAttributes.None;

        ExpTabBg = inactiveBg;
        ExpTabBorder = inactiveBorder;
        ExpTabColor = inactiveText;
        ExpFontAttr = FontAttributes.None;

        ExtTabBg = inactiveBg;
        ExtTabBorder = inactiveBorder;
        ExtTabColor = inactiveText;
        ExtFontAttr = FontAttributes.None;

        var (accent, bg, border) = levelColors[activeKey];
        switch (activeKey)
        {
            case "beginner":
                BegTabBg = bg;
                BegTabBorder = border;
                BegTabColor = accent;
                BegFontAttr = FontAttributes.Bold;
                break;
            case "easy":
                EasyTabBg = bg;
                EasyTabBorder = border;
                EasyTabColor = accent;
                EasyFontAttr = FontAttributes.Bold;
                break;
            case "medium":
                MedTabBg = bg;
                MedTabBorder = border;
                MedTabColor = accent;
                MedFontAttr = FontAttributes.Bold;
                break;
            case "hard":
                HardTabBg = bg;
                HardTabBorder = border;
                HardTabColor = accent;
                HardFontAttr = FontAttributes.Bold;
                break;
            case "expert":
                ExpTabBg = bg;
                ExpTabBorder = border;
                ExpTabColor = accent;
                ExpFontAttr = FontAttributes.Bold;
                break;
            case "extreme":
                ExtTabBg = bg;
                ExtTabBorder = border;
                ExtTabColor = accent;
                ExtFontAttr = FontAttributes.Bold;
                break;
        }
    }

    private (string InactiveBg, string InactiveBorder, string InactiveText) GetInactiveTabColors()
    {
        return IsDarkMode
            ? ("#26263E", "#3A3A58", "#8888AA")
            : ("#E8EBF8", "#C8D0EE", "#6B7398");
    }

    private Dictionary<string, (string Accent, string Bg, string Border)> GetLevelColors()
    {
        if (IsDarkMode)
        {
            return new Dictionary<string, (string Accent, string Bg, string Border)>
            {
                ["beginner"] = ("#7EC4F8", "#1A2D42", "#3A6A9A"),
                ["easy"] = ("#A8E06A", "#1E2E14", "#4A8020"),
                ["medium"] = ("#F5C860", "#2E2410", "#907020"),
                ["hard"] = ("#F08080", "#2E1414", "#903030"),
                ["expert"] = ("#C0BCF8", "#201830", "#6058C0"),
                ["extreme"] = ("#B4A9FF", "#1A1626", "#4E46A8")
            };
        }

        return new Dictionary<string, (string Accent, string Bg, string Border)>
        {
            ["beginner"] = ("#3D78BF", "#E7EEF9", "#C3D5F1"),
            ["easy"] = ("#5C9B31", "#EAF4E8", "#C8E0C0"),
            ["medium"] = ("#B08422", "#FBF2DF", "#ECD9AD"),
            ["hard"] = ("#B24747", "#F9E9E9", "#E9C3C3"),
            ["expert"] = ("#6C5CB2", "#EFEAFC", "#D7C9F3"),
            ["extreme"] = ("#6B5AC4", "#F1EDFF", "#D6CCF7")
        };
    }

    private async Task LoadStatsAsync(string difficultyKey)
    {
        IsBusy = true;
        try
        {
            var difficulty = difficultyKey switch
            {
                "beginner" => Difficulty.Beginner,
                "easy" => Difficulty.Easy,
                "medium" => Difficulty.Medium,
                "hard" => Difficulty.Hard,
                "expert" => Difficulty.Expert,
                "extreme" => Difficulty.Extreme,
                _ => Difficulty.Beginner
            };

            var stats = await _statsService.GetStatsAsync(difficulty);
            GamesWon = stats.GamesWon;
            PerfectWins = stats.PerfectWins;
            BestScore = stats.BestScore;
            BestStreak = stats.BestWinStreak;
            CurrentStreak = stats.CurrentStreak;
            WinRateText = $"Win rate {stats.WinRate:0}%";
            BestTimeText = stats.BestTimeSeconds > 0
                ? stats.BestTimeFormatted
                : "--:--";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
