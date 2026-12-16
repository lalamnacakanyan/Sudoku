using System.ComponentModel;
using System.Threading.Tasks;

using ClassicSudoku.Infrastructure;
using ClassicSudoku.ViewModels;

namespace ClassicSudoku.Views;

public partial class StatsPage : ContentPage
{
    private readonly StatsViewModel _viewModel;

    public StatsPage()
    {
        InitializeComponent();
        _viewModel = ServiceResolver.GetRequiredService<StatsViewModel>();
        BindingContext = _viewModel;
        _viewModel.PropertyChanged += ViewModelOnPropertyChanged;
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
        _viewModel.PropertyChanged -= ViewModelOnPropertyChanged;
        await _viewModel.OnNavigatedFromAsync();
    }

    private void ViewModelOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(StatsViewModel.SelectedDifficulty))
        {
            return;
        }

        _ = Dispatcher.DispatchAsync(async () =>
        {
            await ScrollDifficultyTabIntoViewAsync(_viewModel.SelectedDifficulty);
        });
    }

    private async Task ScrollDifficultyTabIntoViewAsync(string? difficulty)
    {
        if (DifficultyTabsScroll is null)
        {
            return;
        }

        VisualElement? target = difficulty?.ToLowerInvariant() switch
        {
            "beginner" => BeginnerTab,
            "easy" => EasyTab,
            "medium" => MediumTab,
            "hard" => HardTab,
            "expert" => ExpertTab,
            "extreme" => ExtremeTab,
            _ => null
        };

        if (target is null)
        {
            return;
        }

        await Task.Yield();

        try
        {
            await DifficultyTabsScroll.ScrollToAsync(target, ScrollToPosition.MakeVisible, true);
        }
        catch
        {
            // Layout might not be ready yet; ignore.
        }
    }
}
