using ClassicSudoku.Services.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ClassicSudoku.ViewModels;

public class SettingsViewModel : Base.BaseViewModel
{
    private readonly IDataService _dataService;
    private bool _isLoading;

    private bool _timerVisible = true;
    public bool TimerVisible
    {
        get => _timerVisible;
        set
        {
            if (SetProperty(ref _timerVisible, value)) SaveBool("timer_visible", value);
        }
    }
    private bool _mistakeLimit = true;
    public bool MistakeLimit
    {
        get => _mistakeLimit;
        set
        {
            if (SetProperty(ref _mistakeLimit, value)) SaveBool("mistake_limit", value);
        }
    }
    private bool _numberFirst;
    public bool NumberFirst
    {
        get => _numberFirst;
        set
        {
            if (SetProperty(ref _numberFirst, value)) SaveBool("number_first", value);
        }
    }
    private bool _highlightPeer = true;
    public bool HighlightPeer
    {
        get => _highlightPeer;
        set
        {
            if (SetProperty(ref _highlightPeer, value)) SaveBool("highlight_peer", value);
        }
    }
    private bool _animatedScoring = true;
    public bool AnimatedScoring
    {
        get => _animatedScoring;
        set
        {
            if (SetProperty(ref _animatedScoring, value)) SaveBool("animated_scoring", value);
        }
    }
    private bool _completionAnimation = true;
    public bool CompletionAnimation
    {
        get => _completionAnimation;
        set
        {
            if (SetProperty(ref _completionAnimation, value)) SaveBool("completion_animation", value);
        }
    }
    private bool _lightningMode;
    public bool LightningMode
    {
        get => _lightningMode;
        set
        {
            if (SetProperty(ref _lightningMode, value)) SaveBool("lightning_mode", value);
        }
    }
    private bool _remainingNumbers = true;
    public bool RemainingNumbers
    {
        get => _remainingNumbers;
        set
        {
            if (SetProperty(ref _remainingNumbers, value)) SaveBool("remaining_numbers", value);
        }
    }
    private bool _smartHint = true;
    public bool SmartHint
    {
        get => _smartHint;
        set
        {
            if (SetProperty(ref _smartHint, value)) SaveBool("smart_hint", value);
        }
    }
    private string _darkMode = "Light";
    public string DarkMode
    {
        get => _darkMode;
        set
        {
            if (SetProperty(ref _darkMode, value)) SaveDarkMode(value);
        }
    }
    private bool _audioEffect = true;
    public bool AudioEffect
    {
        get => _audioEffect;
        set
        {
            if (SetProperty(ref _audioEffect, value)) SaveBool("audio_effect", value);
        }
    }
    private bool _vibration = true;
    public bool Vibration
    {
        get => _vibration;
        set
        {
            if (SetProperty(ref _vibration, value)) SaveBool("vibration", value);
        }
    }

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


    private void SaveDarkMode(string value)
    {
        if (_isLoading)
        {
            return;
        }

        _ = _dataService.SaveSettingAsync("dark_mode", value);
    }
}
