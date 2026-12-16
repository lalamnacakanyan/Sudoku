using ClassicSudoku.Infrastructure;
using ClassicSudoku.ViewModels;

namespace ClassicSudoku.Views;

public partial class DifficultyPage : ContentPage
{
    private readonly DifficultyViewModel _viewModel;

    public DifficultyPage()
    {
        InitializeComponent();
        _viewModel = ServiceResolver.GetRequiredService<DifficultyViewModel>();
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Load data async (don't block page render)
        _ = _viewModel.OnNavigatedToAsync();
    }

    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        await _viewModel.OnNavigatedFromAsync();
    }
}
