using ClassicSudoku.Services.Interfaces;
using ClassicSudoku.Services.Local;
using ClassicSudoku.Services.Validators;
using ClassicSudoku.ViewModels;
using ClassicSudoku.Views;
using CommunityToolkit.Maui;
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
}
