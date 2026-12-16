using ClassicSudoku.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassicSudoku.ViewModels;

public partial class SettingsViewModel : Base.BaseViewModel
{
    private readonly IDataService _dataService;
    private bool _isLoading;

    [ObservableProperty] private bool timerVisible = true;
    [ObservableProperty] private bool mistakeLimit = true;
    [ObservableProperty] private bool numberFirst;
    [ObservableProperty] private bool highlightPeer = true;
    [ObservableProperty] private bool animatedScoring = true;
    [ObservableProperty] private bool completionAnimation = true;
    [ObservableProperty] private bool lightningMode;
    [ObservableProperty] private bool remainingNumbers = true;
    [ObservableProperty] private bool smartHint = true;
    [ObservableProperty] private string darkMode = "Light";
    [ObservableProperty] private bool audioEffect = true;
    [ObservableProperty] private bool vibration = true;

    public SettingsViewModel(IDataService dataService)
    {
        _dataService = dataService;
    }

    public override async Task OnNavigatedToAsync(IDictionary<string, object>? query = null)
    {
        await base.OnNavigatedToAsync(query);
        _isLoading = true;
        try
        {
            TimerVisible = await GetBoolSettingAsync("timer_visible", true);
            MistakeLimit = await GetBoolSettingAsync("mistake_limit", true);
            NumberFirst = await GetBoolSettingAsync("number_first", false);
            HighlightPeer = await GetBoolSettingAsync("highlight_peer", true);
            AnimatedScoring = await GetBoolSettingAsync("animated_scoring", true);
            CompletionAnimation = await GetBoolSettingAsync("completion_animation", true);
            LightningMode = await GetBoolSettingAsync("lightning_mode", false);
            RemainingNumbers = await GetBoolSettingAsync("remaining_numbers", true);
            SmartHint = await GetBoolSettingAsync("smart_hint", true);
            AudioEffect = await GetBoolSettingAsync("audio_effect", true);
            Vibration = await GetBoolSettingAsync("vibration", true);
            DarkMode = await _dataService.GetSettingAsync("dark_mode") ?? "Light";
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task<bool> GetBoolSettingAsync(string key, bool defaultValue)
    {
        var raw = await _dataService.GetSettingAsync(key);
        if (raw is null)
        {
            return defaultValue;
        }

        return bool.TryParse(raw, out var value) ? value : defaultValue;
    }

    private void SaveBool(string key, bool value)
    {
        if (_isLoading)
        {
            return;
        }

        _ = _dataService.SaveSettingAsync(key, value.ToString());
    }

    partial void OnTimerVisibleChanged(bool value) => SaveBool("timer_visible", value);
    partial void OnMistakeLimitChanged(bool value) => SaveBool("mistake_limit", value);
    partial void OnNumberFirstChanged(bool value) => SaveBool("number_first", value);
    partial void OnHighlightPeerChanged(bool value) => SaveBool("highlight_peer", value);
    partial void OnAnimatedScoringChanged(bool value) => SaveBool("animated_scoring", value);
    partial void OnCompletionAnimationChanged(bool value) => SaveBool("completion_animation", value);
    partial void OnLightningModeChanged(bool value) => SaveBool("lightning_mode", value);
    partial void OnRemainingNumbersChanged(bool value) => SaveBool("remaining_numbers", value);
    partial void OnSmartHintChanged(bool value) => SaveBool("smart_hint", value);
    partial void OnAudioEffectChanged(bool value) => SaveBool("audio_effect", value);
    partial void OnVibrationChanged(bool value) => SaveBool("vibration", value);

    partial void OnDarkModeChanged(string value)
    {
        if (_isLoading)
        {
            return;
        }

        _ = _dataService.SaveSettingAsync("dark_mode", value);
    }
}
