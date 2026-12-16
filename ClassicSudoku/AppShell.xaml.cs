using ClassicSudoku.Views;

namespace ClassicSudoku;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute("home", typeof(HomePage));
        Routing.RegisterRoute("game", typeof(GamePage));
        Routing.RegisterRoute(nameof(GamePage), typeof(GamePage));
        Routing.RegisterRoute("difficulty", typeof(DifficultyPage));
        Routing.RegisterRoute(nameof(DifficultyPage), typeof(DifficultyPage));
        Routing.RegisterRoute("stats", typeof(StatsPage));
        Routing.RegisterRoute("battle", typeof(ComingSoonPage));
        Routing.RegisterRoute("explore", typeof(ComingSoonPage));
    }
}
