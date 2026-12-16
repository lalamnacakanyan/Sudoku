using ClassicSudoku.Services.Interfaces;
using ClassicSudoku.Services.Local;
using ClassicSudoku.Core.Logic;
using ClassicSudoku.ViewModels;
using ClassicSudoku.Views;
using ClassicSudoku.Core.Ads;
using ClassicSudoku.Core.Hints;
using ClassicSudoku.Services.Ads;
using ClassicSudoku.Services.Persistence;
using CommunityToolkit.Maui;
using Plugin.AdMob;
using Plugin.AdMob.Configuration;
using Microsoft.Extensions.Logging;

namespace ClassicSudoku;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            // Consent (UMP) is driven explicitly by AdMobAdService so no ad is requested before it resolves.
            .UseAdMob(automaticallyAskForConsent: false)
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            }) 
            .ConfigureMauiHandlers(handlers =>
            {
#if ANDROID
                handlers.AddHandler(typeof(Shell), typeof(ClassicSudoku.Platforms.Android.CustomShellRenderer));
#endif
            });

        ConfigureAds(builder);

        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddSingleton<DatabaseService>();
        builder.Services.AddSingleton<IDataService, LocalDataService>();
        builder.Services.AddSingleton<IPuzzleService, PuzzleService>();
        builder.Services.AddSingleton<IGameService, GameService>();
        builder.Services.AddSingleton<IStatsService, StatsService>();
        builder.Services.AddSingleton<SudokuValidator>();
        builder.Services.AddSingleton<PuzzleGeneratorService>();
        builder.Services.AddSingleton<PuzzleBankService>();

        builder.Services.AddTransient<HomeViewModel>();
        builder.Services.AddSingleton<GameViewModel>();
        builder.Services.AddTransient<DifficultyViewModel>();
        builder.Services.AddTransient<StatsViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();

        builder.Services.AddTransient<HomePage>();
        builder.Services.AddSingleton<GamePage>();
        builder.Services.AddTransient<DifficultyPage>();
        builder.Services.AddTransient<StatsPage>();
        builder.Services.AddTransient<ComingSoonPage>();
        builder.Services.AddTransient<LoadingPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();

        _ = Task.Run(async () =>
        {
            var bank = app.Services.GetRequiredService<PuzzleBankService>();
            await bank.SeedInitialPuzzlesAsync();
        });

        return app;
    }

    private static void ConfigureAds(MauiAppBuilder builder)
    {
#if DEBUG
        // Debug builds ALWAYS use Google's official test ad units (never real ones).
        AdConfig.UseTestAdUnitIds = true;
#else
        AdConfig.UseTestAdUnitIds = false;
        AdConfig.DefaultBannerAdUnitId = AdIds.Banner;
        AdConfig.DefaultInterstitialAdUnitId = AdIds.Interstitial;
        AdConfig.DefaultRewardedAdUnitId = AdIds.Rewarded;
#endif

#if ANDROID
        builder.Services.AddSingleton<IAdService, AdMobAdService>();
#else
        builder.Services.AddSingleton<IAdService, NoOpAdService>();
#endif
        builder.Services.AddSingleton<IClock, SystemClock>();
        builder.Services.AddSingleton<IAdFrequencyStorage, FileAdFrequencyStorage>();
        builder.Services.AddSingleton(sp => new AdFrequencyPolicy(
            sp.GetRequiredService<IClock>(), new AdFrequencyOptions(), sp.GetRequiredService<IAdFrequencyStorage>()));
        builder.Services.AddSingleton<IHintLedgerStorage, FileHintLedgerStorage>();
        builder.Services.AddSingleton<IHintLedger>(sp => new HintLedger(sp.GetRequiredService<IHintLedgerStorage>()));
        builder.Services.AddSingleton(sp => new HintCoordinator(
            sp.GetRequiredService<IAdService>(), sp.GetRequiredService<IHintLedger>(), sp.GetRequiredService<AdFrequencyPolicy>()));

        // "Remove ads" in-app purchase: hooks only, NOT enabled (no product, no billing library yet).
        builder.Services.AddSingleton<IAdEntitlement, NoAdsEntitlement>();
        builder.Services.AddSingleton<IRemoveAdsPurchase, DisabledRemoveAdsPurchase>();
    }
}
