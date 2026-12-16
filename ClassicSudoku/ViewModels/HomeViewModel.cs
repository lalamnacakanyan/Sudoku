using ClassicSudoku.Core.Ads;
using ClassicSudoku.Core.Enums;
using ClassicSudoku.Services.Ads;
using ClassicSudoku.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClassicSudoku.ViewModels;

public class HomeViewModel : Base.BaseViewModel
{

    // Commands (explicit, no source generators)
    private AsyncRelayCommand? _openPrivacyCommand;
    private AsyncRelayCommand? _openTermsCommand;
    private AsyncRelayCommand? _openAdChoicesCommand;
    private AsyncRelayCommand? _newGameCommand;
    private AsyncRelayCommand? _continueGameCommand;
    private AsyncRelayCommand? _dailyChallengeCommand;
    private AsyncRelayCommand? _howToPlayCommand;
    private AsyncRelayCommand? _settingsCommand;
    public IAsyncRelayCommand OpenPrivacyCommand => _openPrivacyCommand ??= new AsyncRelayCommand(OpenPrivacy);
    public IAsyncRelayCommand OpenTermsCommand => _openTermsCommand ??= new AsyncRelayCommand(OpenTerms);
    public IAsyncRelayCommand OpenAdChoicesCommand => _openAdChoicesCommand ??= new AsyncRelayCommand(OpenAdChoices);
    public IAsyncRelayCommand NewGameCommand => _newGameCommand ??= new AsyncRelayCommand(NewGame);
    public IAsyncRelayCommand ContinueGameCommand => _continueGameCommand ??= new AsyncRelayCommand(ContinueGame);
    public IAsyncRelayCommand DailyChallengeCommand => _dailyChallengeCommand ??= new AsyncRelayCommand(DailyChallenge);
    public IAsyncRelayCommand HowToPlayCommand => _howToPlayCommand ??= new AsyncRelayCommand(HowToPlay);
    public IAsyncRelayCommand SettingsCommand => _settingsCommand ??= new AsyncRelayCommand(Settings);

    private readonly IGameService _gameService;
    private readonly IStatsService _statsService;
    private readonly IAdService _ads;

    private int _totalScore;
    public int TotalScore
    {
        get => _totalScore;
        set => SetProperty(ref _totalScore, value);
    }
    private int _totalGamesWon;
    public int TotalGamesWon
    {
        get => _totalGamesWon;
        set => SetProperty(ref _totalGamesWon, value);
    }
    private int _bestStreak;
    public int BestStreak
    {
        get => _bestStreak;
        set => SetProperty(ref _bestStreak, value);
    }
    private string _bestTimeText = "--:--";
    public string BestTimeText
    {
        get => _bestTimeText;
        set => SetProperty(ref _bestTimeText, value);
    }
    private string _dailyDateText = DateTime.Today.ToString("MMM d");
    public string DailyDateText
    {
        get => _dailyDateText;
        set => SetProperty(ref _dailyDateText, value);
    }

    private bool _hasSavedGame;
    public bool HasSavedGame
    {
        get => _hasSavedGame;
        set => SetProperty(ref _hasSavedGame, value);
    }
    private string _savedGameInfo = string.Empty;
    public string SavedGameInfo
    {
        get => _savedGameInfo;
        set => SetProperty(ref _savedGameInfo, value);
    }
    private bool _isNavigating;
    public bool IsNavigating
    {
        get => _isNavigating;
        set => SetProperty(ref _isNavigating, value);
    }
    private bool _showAdChoices;
    public bool ShowAdChoices
    {
        get => _showAdChoices;
        set => SetProperty(ref _showAdChoices, value);
    }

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

    private Task OpenPrivacy() => AppLinks.OpenAsync(AppLinks.PrivacyPolicy);

    private Task OpenTerms() => AppLinks.OpenAsync(AppLinks.TermsOfUse);

    /// <summary>UMP "privacy options" entry point; only shown where consent regulations require it.</summary>
    private Task OpenAdChoices() => _ads.ShowPrivacyOptionsAsync();

    private Task NewGame() => Shell.Current.GoToAsync("difficulty", animate: false);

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

    private Task DailyChallenge() => Shell.Current.GoToAsync("game", animate: false, parameters: new Dictionary<string, object>
    {
        ["difficulty"] = Difficulty.Beginner.ToString()
    });

    private Task HowToPlay() => Shell.Current.GoToAsync("explore");

    private Task Settings() => Shell.Current.GoToAsync("settings");
}
