using CommunityToolkit.Mvvm.ComponentModel;
using PomodoroFocus.Models;
using PomodoroFocus.Services;

namespace PomodoroFocus.ViewModels;

/// <summary>聚合所有子视图模型，并协调计时完成后的声音、通知与刷新。</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly DataService _data;
    private readonly SoundService _sound;

    public MainViewModel(
        DataService data,
        PomodoroEngine engine,
        SoundService sound,
        TimerViewModel timer,
        TasksViewModel tasks,
        StatsViewModel stats,
        SettingsViewModel settings)
    {
        _data = data;
        _sound = sound;
        Engine = engine;
        Timer = timer;
        Tasks = tasks;
        Stats = stats;
        Settings = settings;

        Engine.PhaseCompleted += OnPhaseCompleted;
        Settings.SettingChanged += OnSettingChanged;
        _data.DataChanged += () => RefreshAll();

        RefreshAll();
    }

    public PomodoroEngine Engine { get; }
    public TimerViewModel Timer { get; }
    public TasksViewModel Tasks { get; }
    public StatsViewModel Stats { get; }
    public SettingsViewModel Settings { get; }

    /// <summary>请求系统通知（标题、内容、是否警示音类型）。</summary>
    public event Action<string, string, bool>? NotifyRequested;

    public void ToggleTimer() => Engine.StartOrPause();

    public void ResetTimer() => Engine.Reset();

    public void SkipTimer() => Engine.Skip();

    public void RefreshAll()
    {
        Timer.Refresh();
        Tasks.Reload();
        Stats.Refresh();
    }

    private void OnSettingChanged(string key)
    {
        switch (key)
        {
            case "FocusMinutes":
            case "ShortBreakMinutes":
            case "LongBreakMinutes":
            case "LongBreakInterval":
                Engine.ApplySettings();
                break;

            case "TestSound":
                _sound.Play(_data.Settings.Ringtone, _data.Settings.Volume);
                return;
        }

        if (key == "DailyGoal")
        {
            Stats.Refresh();
        }

        Timer.Refresh();
        Stats.Refresh();
    }

    private void OnPhaseCompleted(object? sender, PhaseChangedEventArgs e)
    {
        var s = _data.Settings;

        if (s.SoundEnabled)
        {
            _sound.Play(s.Ringtone, s.Volume);
        }

        var (title, message, warning) = BuildNotification(e);
        if (s.NotificationEnabled)
        {
            NotifyRequested?.Invoke(title, message, warning);
        }

        RefreshAll();
    }

    private (string Title, string Message, bool Warning) BuildNotification(PhaseChangedEventArgs e)
    {
        if (e.FocusJustCompleted)
        {
            var current = _data.CurrentTask?.Title;
            var taskPart = string.IsNullOrWhiteSpace(current) ? string.Empty : $"（{current}）";
            var breakName = e.To == TimerPhase.LongBreak ? "长休息" : "短休息";
            return ("一个番茄完成", $"已完成 {_data.Settings.FocusMinutes} 分钟专注{taskPart}，进入{breakName}。", false);
        }

        return ("休息结束", "能量已充满，开始下一轮专注吧！", true);
    }
}
