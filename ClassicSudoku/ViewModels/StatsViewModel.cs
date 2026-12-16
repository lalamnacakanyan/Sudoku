using ClassicSudoku.Core.Enums;
using ClassicSudoku.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClassicSudoku.ViewModels;

public partial class StatsViewModel : Base.BaseViewModel
{
    private readonly IStatsService _statsService;

    [ObservableProperty] private string selectedDifficulty = "beginner";

    [ObservableProperty] private int gamesWon;
    [ObservableProperty] private int perfectWins;
    [ObservableProperty] private string winRateText = "Win rate 0%";
    [ObservableProperty] private string bestTimeText = "--:--";
    [ObservableProperty] private int bestScore;
    [ObservableProperty] private int bestStreak;
    [ObservableProperty] private int currentStreak;

    [ObservableProperty] private string begTabBg = "#1A2D42";
    [ObservableProperty] private string begTabBorder = "#3A6A9A";
    [ObservableProperty] private string begTabColor = "#7EC4F8";
    [ObservableProperty] private FontAttributes begFontAttr = FontAttributes.Bold;

    [ObservableProperty] private string easyTabBg = "#26263E";
    [ObservableProperty] private string easyTabBorder = "#3A3A58";
    [ObservableProperty] private string easyTabColor = "#8888AA";
    [ObservableProperty] private FontAttributes easyFontAttr = FontAttributes.None;

    [ObservableProperty] private string medTabBg = "#26263E";
    [ObservableProperty] private string medTabBorder = "#3A3A58";
    [ObservableProperty] private string medTabColor = "#8888AA";
    [ObservableProperty] private FontAttributes medFontAttr = FontAttributes.None;

    [ObservableProperty] private string hardTabBg = "#26263E";
    [ObservableProperty] private string hardTabBorder = "#3A3A58";
    [ObservableProperty] private string hardTabColor = "#8888AA";
    [ObservableProperty] private FontAttributes hardFontAttr = FontAttributes.None;

    [ObservableProperty] private string expTabBg = "#26263E";
    [ObservableProperty] private string expTabBorder = "#3A3A58";
    [ObservableProperty] private string expTabColor = "#8888AA";
    [ObservableProperty] private FontAttributes expFontAttr = FontAttributes.None;

    [ObservableProperty] private string extTabBg = "#26263E";
    [ObservableProperty] private string extTabBorder = "#3A3A58";
    [ObservableProperty] private string extTabColor = "#8888AA";
    [ObservableProperty] private FontAttributes extFontAttr = FontAttributes.None;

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

    [RelayCommand]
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

    [RelayCommand]
    private Task GoBack()
    {
        return Shell.Current.GoToAsync("//home");
    }

    [RelayCommand]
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
