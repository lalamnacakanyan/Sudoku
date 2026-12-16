using CommunityToolkit.Mvvm.ComponentModel;
using ClassicSudoku.Core.Enums;

namespace ClassicSudoku.Models;

/// <summary>Difficulty card model. Explicit properties (no source generators) so the IDE always resolves them.</summary>
public class DifficultyLevelModel : ObservableObject
{
    private string _name = string.Empty;
    private string _description = string.Empty;
    private string _accentColor = "#378ADD";
    private string _bgColor = "#1E2A3A";
    private string _iconBgColor = "#1A3050";
    private string _badgeBgColor = "#152030";
    private string _iconSource = string.Empty;
    private string _badge = string.Empty;
    private Difficulty? _difficulty;
    private int _bestScore;
    private int _maxScore;
    private int _stars;
    private double _progress;
    private bool _isLocked;

    public string Name { get => _name; set => SetProperty(ref _name, value); }
    public string Description { get => _description; set => SetProperty(ref _description, value); }
    public string AccentColor { get => _accentColor; set => SetProperty(ref _accentColor, value); }
    public string BgColor { get => _bgColor; set => SetProperty(ref _bgColor, value); }
    public string IconBgColor { get => _iconBgColor; set => SetProperty(ref _iconBgColor, value); }
    public string BadgeBgColor { get => _badgeBgColor; set => SetProperty(ref _badgeBgColor, value); }
    public string IconSource { get => _iconSource; set => SetProperty(ref _iconSource, value); }

    public string Badge
    {
        get => _badge;
        set
        {
            if (SetProperty(ref _badge, value)) OnPropertyChanged(nameof(HasBadge));
        }
    }

    public Difficulty? Difficulty { get => _difficulty; set => SetProperty(ref _difficulty, value); }
    public int BestScore { get => _bestScore; set => SetProperty(ref _bestScore, value); }
    public int MaxScore { get => _maxScore; set => SetProperty(ref _maxScore, value); }
    public int Stars { get => _stars; set => SetProperty(ref _stars, value); }
    public double Progress { get => _progress; set => SetProperty(ref _progress, value); }
    public bool IsLocked { get => _isLocked; set => SetProperty(ref _isLocked, value); }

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
