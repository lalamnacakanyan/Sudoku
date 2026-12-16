namespace ClassicSudoku;

public partial class LoadingPage : ContentPage
{
    /// <summary>How long the animation is shown even when startup work finishes sooner.</summary>
    private const int MinimumDurationMs = 2000;

    /// <summary>Hard cap on waiting for startup work, so a slow service can never trap the user here.</summary>
    private const int WarmUpTimeoutMs = 8000;

    private const int CellStaggerMs = 100;

    /// <summary>Spiral order of the 3x3 cells — outer ring first, centre last.</summary>
    private static readonly int[] SweepOrder = { 0, 1, 2, 5, 8, 7, 6, 3, 4 };

    private readonly Func<Page> _nextPageFactory;
    private readonly Func<Task>? _warmUp;
    private readonly CancellationTokenSource _cts = new();
    private bool _started;

    /// <summary>Parameterless constructor for XAML and DI; will not animate without explicit configuration.</summary>
    public LoadingPage() : this(nextPageFactory: () => new AppShell(), warmUp: null)
    {
    }

    public LoadingPage(Func<Page> nextPageFactory, Func<Task>? warmUp = null)
    {
        _nextPageFactory = nextPageFactory;
        _warmUp = warmUp;
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_started)
        {
            return;
        }

        _started = true;
        var token = _cts.Token;

        // Startup work and the minimum on-screen time run in parallel with the animation.
        var minimumDelay = Task.Delay(MinimumDurationMs);
        var warmUp = SafeWarmUpAsync();

        await IntroAsync(token);

        _ = PulseCardAsync(token);
        _ = SweepCellsAsync(token);
        _ = AnimateLoadingTextAsync(token);
        _ = Progress.ProgressTo(0.88, MinimumDurationMs - 200, Easing.CubicOut);

        await Task.WhenAll(minimumDelay, warmUp);
        await FinishAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _cts.Cancel();
    }

    // ── Animation ────────────────────────────────────────────────────────────

    private async Task IntroAsync(CancellationToken token)
    {
        BoardCard.Opacity = 0;
        BoardCard.Scale = 0.72;
        TextBlock.TranslationY = 14;

        _ = BoardCard.FadeTo(1, 380, Easing.CubicOut);
        await BoardCard.ScaleTo(1, 460, Easing.SpringOut);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _ = TextBlock.FadeTo(1, 300, Easing.CubicOut);
        _ = TextBlock.TranslateTo(0, 0, 300, Easing.CubicOut);
        _ = Progress.FadeTo(1, 300, Easing.CubicOut);
    }

    private async Task PulseCardAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            await BoardCard.ScaleTo(1.05, 1000, Easing.SinInOut);

            if (token.IsCancellationRequested)
            {
                return;
            }

            await BoardCard.ScaleTo(1.0, 1000, Easing.SinInOut);
        }
    }

    private async Task SweepCellsAsync(CancellationToken token)
    {
        var cells = CellGrid.Children.OfType<View>().ToArray();

        if (cells.Length == 0)
        {
            return;
        }

        while (!token.IsCancellationRequested)
        {
            foreach (var index in SweepOrder)
            {
                if (index >= cells.Length)
                {
                    continue;
                }

                var cell = cells[index];
                _ = cell.FadeTo(1, 220, Easing.CubicOut);
                _ = cell.ScaleTo(1, 280, Easing.SpringOut);

                if (!await DelayAsync(CellStaggerMs, token))
                {
                    return;
                }
            }

            if (!await DelayAsync(400, token))
            {
                return;
            }

            foreach (var cell in cells)
            {
                _ = cell.FadeTo(0, 260, Easing.CubicIn);
                _ = cell.ScaleTo(0.55, 260, Easing.CubicIn);
            }

            if (!await DelayAsync(320, token))
            {
                return;
            }
        }
    }

    private async Task AnimateLoadingTextAsync(CancellationToken token)
    {
        const string baseText = "loading...";
        var dots = 0;

        while (!token.IsCancellationRequested)
        {
            LoadingText.Text = baseText + new string('.', dots);
            dots = (dots + 1) % 4;

            if (!await DelayAsync(320, token))
            {
                return;
            }
        }
    }

    // ── Startup work & handoff ───────────────────────────────────────────────

    private async Task SafeWarmUpAsync()
    {
        if (_warmUp is null)
        {
            return;
        }

        try
        {
            // Never let a failing or hanging service keep the loading screen up.
            await Task.WhenAny(_warmUp(), Task.Delay(WarmUpTimeoutMs));
        }
        catch
        {
            // Warm-up is an optimisation — the game still works without it.
        }
    }

    private async Task FinishAsync()
    {
        _cts.Cancel();

        await Progress.ProgressTo(1, 200, Easing.CubicOut);
        await Root.FadeTo(0, 240, Easing.CubicIn);

        if (Application.Current is { } app)
        {
            app.MainPage = _nextPageFactory();
        }
    }

    private static async Task<bool> DelayAsync(int milliseconds, CancellationToken token)
    {
        try
        {
            await Task.Delay(milliseconds, token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
