using ClassicSudoku.Core.Ads;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Services.Ads;
using ClassicSudoku.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClassicSudoku.ViewModels;

public partial class HomeViewModel : Base.BaseViewModel
{
    private readonly IGameService _gameService;
    private readonly IStatsService _statsService;
    private readonly IAdService _ads;

    [ObservableProperty] private int totalScore;
    [ObservableProperty] private int totalGamesWon;
    [ObservableProperty] private int bestStreak;
    [ObservableProperty] private string bestTimeText = "--:--";
    [ObservableProperty] private string dailyDateText = DateTime.Today.ToString("MMM d");

    [ObservableProperty] private bool hasSavedGame;
    [ObservableProperty] private string savedGameInfo = string.Empty;
    [ObservableProperty] private bool isNavigating;
    [ObservableProperty] private bool showAdChoices;

    public HomeViewModel(IGameService gameService, IStatsService statsService, IAdService ads)
    {
        _ads = ads;
        _gameService = gameService;
        _statsService = statsService;
    }

    public override async Task OnNavigatedToAsync(IDictionary<string, object>? query = null)
    {
        await base.OnNavigatedToAsync(query);
        IsNavigating = false;  // Show buttons when returning to home
        await LoadStatsAsync();
        UpdateSavedGameState();
        ShowAdChoices = _ads.IsPrivacyOptionsRequired;
    }

    private async Task LoadStatsAsync()
    {
        var difficulties = new[]
        {
            Difficulty.Beginner,
            Difficulty.Easy,
            Difficulty.Medium,
            Difficulty.Hard,
            Difficulty.Expert,
            Difficulty.Extreme
        };

        var stats = await Task.WhenAll(difficulties.Select(_statsService.GetStatsAsync));

        TotalGamesWon = stats.Sum(s => s.GamesWon);
        BestStreak = stats.Max(s => s.BestWinStreak);
        TotalScore = stats.Sum(s => s.BestScore);

        var bestTimes = stats.Where(s => s.BestTimeSeconds > 0).Select(s => s.BestTimeSeconds).ToList();
        BestTimeText = bestTimes.Count > 0
            ? TimeSpan.FromSeconds(bestTimes.Min()).ToString(@"mm\:ss")
            : "--:--";
    }

    private void UpdateSavedGameState()
    {
        var session = _gameService.CurrentSession;
        HasSavedGame = session?.Status is GameStatus.Paused or GameStatus.InProgress;

        if (HasSavedGame && session is not null)
        {
            SavedGameInfo = $"{session.Elapsed:mm\\:ss} - {session.Difficulty}";
        }
        else
        {
            SavedGameInfo = string.Empty;
        }
    }

    [RelayCommand]
    private Task OpenPrivacy() => AppLinks.OpenAsync(AppLinks.PrivacyPolicy);

    [RelayCommand]
    private Task OpenTerms() => AppLinks.OpenAsync(AppLinks.TermsOfUse);

    /// <summary>UMP "privacy options" entry point; only shown where consent regulations require it.</summary>
    [RelayCommand]
    private Task OpenAdChoices() => _ads.ShowPrivacyOptionsAsync();

    [RelayCommand]
    private Task NewGame() => Shell.Current.GoToAsync("difficulty", animate: false);

    [RelayCommand]
    private async Task ContinueGame()
    {
        if (!HasSavedGame)
        {
            return;
        }

        IsNavigating = true;
        _gameService.ResumeGame();
        await Shell.Current.GoToAsync("game", animate: false);
    }

    [RelayCommand]
    private Task DailyChallenge() => Shell.Current.GoToAsync("game", animate: false, parameters: new Dictionary<string, object>
    {
        ["difficulty"] = Difficulty.Beginner.ToString()
    });

    [RelayCommand]
    private Task HowToPlay() => Shell.Current.GoToAsync("explore");

    [RelayCommand]
    private Task Settings() => Shell.Current.GoToAsync("settings");
}
