using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PomodoroFocus.Models;
using PomodoroFocus.Services;

namespace PomodoroFocus.ViewModels;

/// <summary>设置页视图模型；任何字段变更立即持久化并广播 SettingChanged。</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly DataService _data;
    private AppSettings S => _data.Settings;

    public SettingsViewModel(DataService data)
    {
        _data = data;
    }

    /// <summary>设置项变更事件，参数为设置名，用于通知外部服务即时生效。</summary>
    public event Action<string>? SettingChanged;

    public RingtoneType[] RingtoneOptions { get; } =
        Enum.GetValues<RingtoneType>();

    public AppThemeMode[] ThemeOptions { get; } =
        Enum.GetValues<AppThemeMode>();

    public int FocusMinutes
    {
        get => S.FocusMinutes;
        set => SetAndSave(S.FocusMinutes, v => S.FocusMinutes = v, value, nameof(FocusMinutes));
    }

    public int ShortBreakMinutes
    {
        get => S.ShortBreakMinutes;
        set => SetAndSave(S.ShortBreakMinutes, v => S.ShortBreakMinutes = v, value, nameof(ShortBreakMinutes));
    }

    public int LongBreakMinutes
    {
        get => S.LongBreakMinutes;
        set => SetAndSave(S.LongBreakMinutes, v => S.LongBreakMinutes = v, value, nameof(LongBreakMinutes));
    }

    public int LongBreakInterval
    {
        get => S.LongBreakInterval;
        set => SetAndSave(S.LongBreakInterval, v => S.LongBreakInterval = v, value, nameof(LongBreakInterval));
    }

    public int DailyGoal
    {
        get => S.DailyGoal;
        set => SetAndSave(S.DailyGoal, v => S.DailyGoal = v, value, nameof(DailyGoal));
    }

    public bool AutoStartBreak
    {
        get => S.AutoStartBreak;
        set => SetAndSave(S.AutoStartBreak, v => S.AutoStartBreak = v, value, nameof(AutoStartBreak));
    }

    public bool AutoStartFocus
    {
        get => S.AutoStartFocus;
        set => SetAndSave(S.AutoStartFocus, v => S.AutoStartFocus = v, value, nameof(AutoStartFocus));
    }

    public bool SoundEnabled
    {
        get => S.SoundEnabled;
        set => SetAndSave(S.SoundEnabled, v => S.SoundEnabled = v, value, nameof(SoundEnabled));
    }

    public RingtoneType Ringtone
    {
        get => S.Ringtone;
        set => SetAndSave(S.Ringtone, v => S.Ringtone = v, value, nameof(Ringtone));
    }

    public int Volume
    {
        get => S.Volume;
        set => SetAndSave(S.Volume, v => S.Volume = v, value, nameof(Volume));
    }

    public bool NotificationEnabled
    {
        get => S.NotificationEnabled;
        set => SetAndSave(S.NotificationEnabled, v => S.NotificationEnabled = v, value, nameof(NotificationEnabled));
    }

    public bool GlobalHotkeyEnabled
    {
        get => S.GlobalHotkeyEnabled;
        set => SetAndSave(S.GlobalHotkeyEnabled, v => S.GlobalHotkeyEnabled = v, value, nameof(GlobalHotkeyEnabled));
    }

    public bool CloseToTray
    {
        get => S.CloseToTray;
        set => SetAndSave(S.CloseToTray, v => S.CloseToTray = v, value, nameof(CloseToTray));
    }

    public bool StartMinimized
    {
        get => S.StartMinimized;
        set => SetAndSave(S.StartMinimized, v => S.StartMinimized = v, value, nameof(StartMinimized));
    }

    public bool AlwaysOnTop
    {
        get => S.AlwaysOnTop;
        set => SetAndSave(S.AlwaysOnTop, v => S.AlwaysOnTop = v, value, nameof(AlwaysOnTop));
    }

    public AppThemeMode ThemeMode
    {
        get => S.ThemeMode;
        set => SetAndSave(S.ThemeMode, v => S.ThemeMode = v, value, nameof(ThemeMode));
    }

    private void SetAndSave<T>(T oldValue, Action<T> writer, T value, string name)
    {
        if (EqualityComparer<T>.Default.Equals(oldValue, value))
        {
            return;
        }
        writer(value);
        _data.Save();
        OnPropertyChanged(name);
        SettingChanged?.Invoke(name);
    }

    [RelayCommand]
    private void TestSound() => SettingChanged?.Invoke("TestSound");

    /// <summary>外部数据被替换后刷新全部绑定。</summary>
    public void RefreshAll()
    {
        foreach (var name in new[]
        {
            nameof(FocusMinutes), nameof(ShortBreakMinutes), nameof(LongBreakMinutes),
            nameof(LongBreakInterval), nameof(DailyGoal), nameof(AutoStartBreak),
            nameof(AutoStartFocus), nameof(SoundEnabled), nameof(Ringtone), nameof(Volume),
            nameof(NotificationEnabled), nameof(GlobalHotkeyEnabled), nameof(CloseToTray),
            nameof(StartMinimized), nameof(AlwaysOnTop), nameof(ThemeMode)
        })
        {
            OnPropertyChanged(name);
        }
    }
}
