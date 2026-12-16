using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClassicSudoku.ViewModels.Base;

/// <summary>
/// Shared view-model base. Written with explicit properties (no source generators) so the members that
/// every page binds to are always visible to the IDE, even before the first successful build.
/// </summary>
public class BaseViewModel : ObservableObject
{
    private bool _isBusy;
    private string _title = string.Empty;
    private bool _isDarkMode = Preferences.Get("app_theme", "dark") == "dark";
    private RelayCommand? _themeToggleCommand;

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (SetProperty(ref _isBusy, value)) OnPropertyChanged(nameof(IsNotBusy));
        }
    }

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public bool IsDarkMode
    {
        get => _isDarkMode;
        set
        {
            if (!SetProperty(ref _isDarkMode, value)) return;
            OnPropertyChanged(nameof(ThemeIcon));
            OnThemeChanged(value);
        }
    }

    public bool IsNotBusy => !IsBusy;

    public string ThemeIcon => IsDarkMode ? "☀" : "\U0001F319";

    protected virtual void OnThemeChanged(bool isDark)
    {
    }

    public IRelayCommand ThemeToggleCommand => _themeToggleCommand ??= new RelayCommand(ThemeToggle);

    private void ThemeToggle()
    {
        IsDarkMode = !IsDarkMode;
        Preferences.Set("app_theme", IsDarkMode ? "dark" : "light");
        App.ApplyTheme(IsDarkMode);
    }

    public virtual Task OnNavigatedToAsync(IDictionary<string, object>? query = null)
    {
        IsDarkMode = Preferences.Get("app_theme", "dark") == "dark";
        App.ApplyTheme(IsDarkMode);
        return Task.CompletedTask;
    }

    public virtual Task OnNavigatedFromAsync() => Task.CompletedTask;
}
