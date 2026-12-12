using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PomodoroFocus.Models;
using PomodoroFocus.Services;

namespace PomodoroFocus.ViewModels;

/// <summary>周期进度点（显示距离长休息的进度）。</summary>
public sealed class CycleDot
{
    public bool Filled { get; init; }
}

/// <summary>计时页视图模型。</summary>
public sealed partial class TimerViewModel : ObservableObject
{
    private readonly DataService _data;

    public TimerViewModel(PomodoroEngine engine, DataService data)
    {
        Engine = engine;
        _data = data;
        Engine.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(PomodoroEngine.CycleCount)
                or nameof(PomodoroEngine.Phase)
                or nameof(PomodoroEngine.IsRunning))
            {
                RaiseTimerDerivedProps();
            }
        };
        RaiseTimerDerivedProps();
    }

    public PomodoroEngine Engine { get; }

    public ObservableCollection<CycleDot> CycleDots { get; } = [];

    [ObservableProperty]
    private string _primaryButtonText = "开始专注";

    [ObservableProperty]
    private string _currentTaskTitle = "未选择任务";

    [ObservableProperty]
    private bool _hasCurrentTask;

    [ObservableProperty]
    private string _todayGoalText = string.Empty;

    [ObservableProperty]
    private int _todayCount;

    public void Refresh()
    {
        var task = _data.CurrentTask;
        HasCurrentTask = task is not null;
        CurrentTaskTitle = task?.Title ?? "未选择任务（可在“任务”页添加）";
        TodayCount = _data.TodayCount;
        TodayGoalText = $"今日 {TodayCount} / {_data.Settings.DailyGoal} 个番茄";
        RaiseTimerDerivedProps();
    }

    private void RaiseTimerDerivedProps()
    {
        PrimaryButtonText = Engine.IsRunning ? "暂停" : Engine.State == TimerState.Paused ? "继续" : "开始";
        CycleDots.Clear();
        var interval = Math.Max(1, _data.Settings.LongBreakInterval);
        var filled = Engine.CycleCount % interval;
        for (var i = 0; i < interval; i++)
        {
            CycleDots.Add(new CycleDot { Filled = i < filled });
        }
        OnPropertyChanged(nameof(CycleDots));
    }

    [RelayCommand]
    private void Toggle() => Engine.StartOrPause();

    [RelayCommand]
    private void Reset() => Engine.Reset();

    [RelayCommand]
    private void Skip() => Engine.Skip();

    [RelayCommand]
    private void SwitchToFocus() => Engine.SwitchPhase(TimerPhase.Focus);

    [RelayCommand]
    private void SwitchToShortBreak() => Engine.SwitchPhase(TimerPhase.ShortBreak);

    [RelayCommand]
    private void SwitchToLongBreak() => Engine.SwitchPhase(TimerPhase.LongBreak);
}
