using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ClassicSudoku.ViewModels.Base;

public partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool isBusy;

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThemeIcon))]
    private bool isDarkMode = Preferences.Get("app_theme", "dark") == "dark";

    public bool IsNotBusy => !IsBusy;

    public string ThemeIcon => IsDarkMode ? "\u2600" : "\U0001F319";

    partial void OnIsDarkModeChanged(bool value)
    {
        OnThemeChanged(value);
    }

    protected virtual void OnThemeChanged(bool isDark)
    {
    }

    [RelayCommand]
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
