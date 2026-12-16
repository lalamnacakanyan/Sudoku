using ClassicSudoku.Infrastructure;
using ClassicSudoku.Services.Local;
using ClassicSudoku.ViewModels;

namespace ClassicSudoku.Views;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _viewModel;
    private static bool _prewarmCompleted;
    private static readonly object PrewarmGate = new();

    public HomePage()
    {
        InitializeComponent();
        _viewModel = ServiceResolver.GetRequiredService<HomeViewModel>();
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Load data async (don't block page render)
        _ = _viewModel.OnNavigatedToAsync();
        PrewarmFirstGameOpen();
    }

    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        await _viewModel.OnNavigatedFromAsync();
    }

    private void PrewarmFirstGameOpen()
    {
        lock (PrewarmGate)
        {
            if (_prewarmCompleted)
            {
                return;
            }

            _prewarmCompleted = true;
        }

        // Warm game page + board controls while user is on home screen.
        Dispatcher.Dispatch(() =>
        {
            try
            {
                _ = ServiceResolver.GetRequiredService<GamePage>();
            }
            catch
            {
                lock (PrewarmGate)
                {
                    _prewarmCompleted = false;
                }
            }
        });

        // Warm first session creation path in background.
        _ = Task.Run(async () =>
        {
            try
            {
                var gameService = ServiceResolver.GetRequiredService<GameService>();
                await gameService.PrewarmAsync();
            }
            catch
            {
                lock (PrewarmGate)
                {
                    _prewarmCompleted = false;
                }
            }
        });
    }
}
