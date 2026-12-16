using CommunityToolkit.Mvvm.ComponentModel;
using ClassicSudoku.Core.Enums;

namespace ClassicSudoku.Models;

public partial class DifficultyLevelModel : ObservableObject
{
    [ObservableProperty] private string name = string.Empty;
    [ObservableProperty] private string description = string.Empty;
    [ObservableProperty] private string accentColor = "#378ADD";
    [ObservableProperty] private string bgColor = "#1E2A3A";
    [ObservableProperty] private string iconBgColor = "#1A3050";
    [ObservableProperty] private string badgeBgColor = "#152030";
    [ObservableProperty] private string iconSource = string.Empty;
    private string _badge = string.Empty;

    public string Badge
    {
        get => _badge;
        set
        {
            if (SetProperty(ref _badge, value)) OnPropertyChanged(nameof(HasBadge));
        }
    }
    [ObservableProperty] private Difficulty? difficulty;
    [ObservableProperty] private int bestScore;
    [ObservableProperty] private int maxScore;
    [ObservableProperty] private int stars;
    [ObservableProperty] private double progress;
    [ObservableProperty] private bool isLocked;

    public bool HasBadge => !string.IsNullOrEmpty(Badge);

    // Internal palette cache — set once by MakeLevel(), used by PatchColors()
    // to swap dark/light colors without rebuilding objects or collections.
    internal string BgDark     = string.Empty;
    internal string BgLight    = string.Empty;
    internal string IconDark   = string.Empty;
    internal string IconLight  = string.Empty;
    internal string BadgeDark  = string.Empty;
    internal string BadgeLight = string.Empty;
}