using ClassicSudoku.ViewModels.Base;

namespace ClassicSudoku.Views;

public partial class ComingSoonPage : ContentPage
{
    private readonly BaseViewModel _viewModel = new();

    public ComingSoonPage()
    {
        InitializeComponent();
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        // Load data async (don't block page render)
        _ = _viewModel.OnNavigatedToAsync();
    }
}
