using ClassicSudoku.Core.Ads;
using ClassicSudoku.Infrastructure;
using ClassicSudoku.Services.Ads;
using Plugin.AdMob;
using ClassicSudoku.ViewModels;
using System.ComponentModel;

namespace ClassicSudoku.Views;

public partial class GamePage : ContentPage
{
    private readonly GameViewModel _viewModel;
    private const double BoardHorizontalMargin = 1;
    private int _lastScore;
    private bool _isScoreAnimating;
    private bool _bannerAdded;

    public GamePage()
    {
        InitializeComponent();
        _viewModel = ServiceResolver.GetRequiredService<GameViewModel>();
        BindingContext = _viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        SizeChanged += OnPageSizeChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        UpdateBoardSize();
        _lastScore = _viewModel.Score;
        _ = ShowBannerWhenAllowedAsync();
        // Load game data async (don't block page render)
        _ = _viewModel.OnNavigatedToAsync();
    }

    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        await _viewModel.OnNavigatedFromAsync();
    }

    protected override bool OnBackButtonPressed()
    {
        if (_viewModel.BackToHomeCommand.CanExecute(null))
        {
            _viewModel.BackToHomeCommand.Execute(null);
        }

        return true;
    }

    private async Task ShowBannerWhenAllowedAsync()
    {
        if (_bannerAdded) return;
        try
        {
            var ads = ServiceResolver.GetRequiredService<IAdService>();
            var entitlement = ServiceResolver.GetRequiredService<IAdEntitlement>();
            if (entitlement.AdsRemoved) return;

            // Consent first: no ad request (not even a banner) before the UMP flow allows it.
            await ads.InitializeAsync();
            if (!ads.CanRequestAds || _bannerAdded) return;

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                BannerHost.Content = new BannerAd { AdUnitId = AdIds.Banner };
                _bannerAdded = true;
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Banner not shown: {ex.Message}");
        }
    }

    private void OnPageSizeChanged(object? sender, EventArgs e)
    {
        UpdateBoardSize();
    }

    private void UpdateBoardSize()
    {
        if (Width <= 0)
        {
            return;
        }

        // Width-limited on portrait phones; height-limited on landscape; capped on tablets so it stays usable.
        const double reservedForControls = 380; // header + tool row + number pad + banner
        var byWidth = Width - (BoardHorizontalMargin * 2);
        var byHeight = Height > 0 ? Height - reservedForControls : byWidth;
        var boardSize = Math.Max(180, Math.Min(Math.Min(byWidth, byHeight), 640));
        SudokuBoard.WidthRequest = boardSize;
        SudokuBoard.HeightRequest = boardSize;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(GameViewModel.Score))
        {
            if (e.PropertyName == nameof(GameViewModel.IsDarkMode))
            {
                MainThread.BeginInvokeOnMainThread(() => SudokuBoard.RefreshVisual());
            }

            return;
        }

        var newScore = _viewModel.Score;
        var increased = newScore > _lastScore;
        _lastScore = newScore;

        if (!increased)
        {
            return;
        }

        _ = AnimateScorePulseAsync();
    }

    private async Task AnimateScorePulseAsync()
    {
        if (_isScoreAnimating)
        {
            return;
        }

        _isScoreAnimating = true;
        try
        {
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await ScoreValueLabel.ScaleTo(1.22, 110, Easing.CubicOut);
                await ScoreValueLabel.ScaleTo(1.0, 120, Easing.CubicIn);
            });
        }
        finally
        {
            _isScoreAnimating = false;
        }
    }
}
