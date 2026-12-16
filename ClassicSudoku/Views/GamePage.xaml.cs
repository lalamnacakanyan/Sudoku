using ClassicSudoku.Infrastructure;
using ClassicSudoku.ViewModels;
using System.ComponentModel;

namespace ClassicSudoku.Views;

public partial class GamePage : ContentPage
{
    private readonly GameViewModel _viewModel;
    private const double BoardHorizontalMargin = 1;
    private int _lastScore;
    private bool _isScoreAnimating;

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

        var boardSize = Math.Max(0, Width - (BoardHorizontalMargin * 2));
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
