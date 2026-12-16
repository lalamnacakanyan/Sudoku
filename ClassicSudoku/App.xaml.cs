using ClassicSudoku.Core.Ads;
using ClassicSudoku.Services.Interfaces;
using ClassicSudoku.Services.Local;
using ClassicSudoku.Views;
using ClassicSudoku.Controls;
using ClassicSudoku.Resources.Styles.Themes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui;
using Microsoft.Maui.Platform;

namespace ClassicSudoku;

public partial class App : Application
{
    private readonly IServiceProvider _services;
    private bool _pageWarmupStarted;
    private bool _handlerWarmupCompleted;

    public App(AppShell appShell, IServiceProvider services)
    {
        _services = services;
        InitializeComponent();

        // Apply theme immediately (fast operation)
        ApplyTheme(Preferences.Get("app_theme", "dark") == "dark");

        // Show loading page with animation
        MainPage = new LoadingPage(nextPageFactory: () => appShell, warmUp: WarmUpAsync);

        // Warmup in background (doesn't block UI)
        MainThread.BeginInvokeOnMainThread(PrewarmGameDependencies);
    }

    /// <summary>
    /// Startup work the loading screen waits for. Every step here is idempotent,
    /// so it is safe to run alongside <see cref="PrewarmGameDependencies"/>.
    /// </summary>
    private async Task WarmUpAsync()
    {
        await _services.GetRequiredService<PuzzleBankService>().WarmUpAsync();

        // Bring back an unfinished game (it returns Paused; the player taps Continue).
        if (_services.GetService<IGameService>() is { } games)
        {
            await games.RestoreSavedGameAsync();
        }

        // UMP consent first, then ads. Runs in the background: the game never waits for ads.
        _ = Task.Run(async () =>
        {
            try { await _services.GetRequiredService<IAdService>().InitializeAsync(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Ad init failed: {ex.Message}"); }
        });

        if (_services.GetService<IGameService>() is GameService gameService)
        {
            await gameService.PrewarmAsync();
        }
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = base.CreateWindow(activationState);

        // Leaving the app (home button, call, task switcher, screen off) pauses the timer and saves right away,
        // so nothing is lost if Android later kills the process.
        window.Deactivated += (_, _) => _services.GetService<IGameService>()?.OnAppBackgrounded();
        window.Stopped += (_, _) => _services.GetService<IGameService>()?.OnAppBackgrounded();
        return window;
    }

    public static void ApplyTheme(bool isDark)
    {
        var resources = Current?.Resources;
        if (resources is null)
        {
            return;
        }

        var themeDictionaries = resources.MergedDictionaries
            .Where(d =>
                d is DarkTheme ||
                d is LightTheme ||
                d.Source?.OriginalString?.Contains("Resources/Styles/Themes/", StringComparison.OrdinalIgnoreCase) == true)
            .ToList();

        foreach (var dict in themeDictionaries)
        {
            resources.MergedDictionaries.Remove(dict);
        }

        resources.MergedDictionaries.Add(isDark
            ? new DarkTheme()
            : new LightTheme());
    }

    private void PrewarmGameDependencies()
    {
        if (_services.GetService<IGameService>() is GameService gameService)
        {
            _ = Task.Run(gameService.PrewarmAsync);
        }

        if (_pageWarmupStarted)
        {
            return;
        }

        _pageWarmupStarted = true;
        Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(500), () =>
        {
            try
            {
                // Force SudokuGridControl static initialization
                var gridControl = new SudokuGridControl();

                var gamePage = _services.GetRequiredService<Views.GamePage>();
                
                // Trigger layout on the page even if not visible
                gamePage.Measure(double.PositiveInfinity, double.PositiveInfinity);

                TryWarmupGamePageHandler(0);
            }
            catch
            {
                _pageWarmupStarted = false;
            }
        });
    }

    private void TryWarmupGamePageHandler(int attempt)
    {
        if (_handlerWarmupCompleted || attempt > 15)
        {
            return;
        }

        var gamePage = _services.GetRequiredService<GamePage>();
        var mauiContext = MainPage?.Handler?.MauiContext;

        if (mauiContext is null)
        {
            Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(200), () => TryWarmupGamePageHandler(attempt + 1));
            return;
        }

        _ = gamePage.ToHandler(mauiContext);
        _handlerWarmupCompleted = true;
    }
}
