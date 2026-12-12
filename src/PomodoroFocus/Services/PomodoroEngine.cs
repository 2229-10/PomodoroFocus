using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Dispatching;
using PomodoroFocus.Models;

namespace PomodoroFocus.Services;

/// <summary>阶段切换事件参数。</summary>
public sealed class PhaseChangedEventArgs(TimerPhase from, TimerPhase to, bool focusJustCompleted) : EventArgs
{
    public TimerPhase From { get; } = from;
    public TimerPhase To { get; } = to;
    public bool FocusJustCompleted { get; } = focusJustCompleted;
}

/// <summary>番茄钟计时引擎：负责阶段流转、倒计时与快照持久化。</summary>
public sealed partial class PomodoroEngine : ObservableObject
{
    private readonly DataService _data;
    private readonly DispatcherQueueTimer _timer;

    [ObservableProperty]
    private TimerPhase _phase = TimerPhase.Focus;

    [ObservableProperty]
    private TimerState _state = TimerState.Stopped;

    [ObservableProperty]
    private int _remainingSeconds;

    [ObservableProperty]
    private int _totalSeconds;

    /// <summary>当前工作周期内已完成的番茄数。</summary>
    [ObservableProperty]
    private int _cycleCount;

    /// <summary>阶段自然结束时触发（UI 层据此播放声音、弹通知）。</summary>
    public event EventHandler<PhaseChangedEventArgs>? PhaseCompleted;

    public PomodoroEngine(DataService data, DispatcherQueue dispatcherQueue)
    {
        _data = data;
        _timer = dispatcherQueue.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += OnTick;
        _timer.Stop();

        TotalSeconds = RemainingSeconds = Settings.FocusMinutes * 60;
        CycleCount = data.Data.CyclePomodoroCount;
    }

    private AppSettings Settings => _data.Settings;

    /// <summary>当前阶段总进度（0-1），供圆环绑定。</summary>
    public double Progress =>
        TotalSeconds <= 0 ? 0 : 1d - (double)RemainingSeconds / TotalSeconds;

    public string TimeText =>
        TimeSpan.FromSeconds(Math.Max(0, RemainingSeconds)).ToString(@"mm\:ss");

    public bool IsRunning => State == TimerState.Running;

    /// <summary>距下一次长休息还需完成的番茄数。</summary>
    public int PomodorosUntilLongBreak =>
        Settings.LongBreakInterval - (CycleCount % Settings.LongBreakInterval);

    public void StartOrPause()
    {
        if (State == TimerState.Running)
        {
            Pause();
        }
        else
        {
            Start();
        }
    }

    public void Start()
    {
        if (RemainingSeconds <= 0)
        {
            Reset();
        }
        State = TimerState.Running;
        _timer.Start();
        RaiseStateProps();
        SaveSnapshot();
    }

    public void Pause()
    {
        if (State != TimerState.Running)
        {
            return;
        }
        State = TimerState.Paused;
        _timer.Stop();
        RaiseStateProps();
        SaveSnapshot();
    }

    /// <summary>重置当前阶段为满时长并停止。</summary>
    public void Reset()
    {
        _timer.Stop();
        State = TimerState.Stopped;
        TotalSeconds = RemainingSeconds = GetPhaseLength(Phase);
        RaiseStateProps();
        ClearSnapshot();
    }

    /// <summary>跳过当前阶段（不计番茄），直接进入下一阶段。</summary>
    public void Skip()
    {
        var from = Phase;
        var to = GetNextPhase(from, focusCompleted: false);
        EnterPhase(to, startedNaturally: false);
        PhaseCompleted?.Invoke(this, new PhaseChangedEventArgs(from, to, false));
    }

    /// <summary>切换到指定阶段（手动切页时使用，停止状态）。</summary>
    public void SwitchPhase(TimerPhase phase)
    {
        if (phase is TimerPhase.Idle || phase == Phase)
        {
            return;
        }
        _timer.Stop();
        State = TimerState.Stopped;
        Phase = phase;
        TotalSeconds = RemainingSeconds = GetPhaseLength(phase);
        RaiseStateProps();
        ClearSnapshot();
    }

    /// <summary>设置变更后刷新时长（仅在未运行时重置当前阶段）。</summary>
    public void ApplySettings()
    {
        if (State == TimerState.Stopped)
        {
            TotalSeconds = RemainingSeconds = GetPhaseLength(Phase);
        }
        OnPropertyChanged(nameof(PomodorosUntilLongBreak));
        RaiseStateProps();
    }

    private void OnTick(DispatcherQueueTimer sender, object args)
    {
        RemainingSeconds--;
        if (RemainingSeconds <= 0)
        {
            RemainingSeconds = 0;
            CompleteCurrentPhase();
        }
        RaiseStateProps();
    }

    private void CompleteCurrentPhase()
    {
        _timer.Stop();

        var from = Phase;
        var focusCompleted = from == TimerPhase.Focus;

        if (focusCompleted)
        {
            CycleCount++;
            _data.Data.CyclePomodoroCount = CycleCount;
            _data.AddFocusRecord(Settings.FocusMinutes);
        }

        var to = GetNextPhase(from, focusCompleted);
        EnterPhase(to, startedNaturally: true);
        PhaseCompleted?.Invoke(this, new PhaseChangedEventArgs(from, to, focusCompleted));
    }

    private void EnterPhase(TimerPhase to, bool startedNaturally)
    {
        Phase = to;
        TotalSeconds = RemainingSeconds = GetPhaseLength(to);

        var autoStart = to == TimerPhase.Focus
            ? Settings.AutoStartFocus
            : Settings.AutoStartBreak;

        if (startedNaturally && autoStart)
        {
            State = TimerState.Running;
            _timer.Start();
        }
        else
        {
            State = TimerState.Stopped;
            _timer.Stop();
        }

        RaiseStateProps();
        SaveSnapshot();
    }

    private TimerPhase GetNextPhase(TimerPhase current, bool focusCompleted)
    {
        return current switch
        {
            TimerPhase.Focus =>
                focusCompleted && CycleCount > 0 &&
                CycleCount % Settings.LongBreakInterval == 0
                    ? TimerPhase.LongBreak
                    : TimerPhase.ShortBreak,
            _ => TimerPhase.Focus
        };
    }

    private int GetPhaseLength(TimerPhase phase) => phase switch
    {
        TimerPhase.ShortBreak => Settings.ShortBreakMinutes * 60,
        TimerPhase.LongBreak => Settings.LongBreakMinutes * 60,
        _ => Settings.FocusMinutes * 60
    };

    private void RaiseStateProps()
    {
        OnPropertyChanged(nameof(TimeText));
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(IsRunning));
        OnPropertyChanged(nameof(PomodorosUntilLongBreak));
    }

    // —— 快照：关闭后重开可恢复未完成的计时 ——

    public void SaveSnapshot()
    {
        if (State == TimerState.Stopped)
        {
            ClearSnapshot();
            return;
        }
        _data.Data.SavedPhase = Phase;
        _data.Data.SavedRemainingSeconds = RemainingSeconds;
        _data.Data.SavedTotalSeconds = TotalSeconds;
        _data.Data.SavedAt = DateTime.Now;
        _data.Data.CyclePomodoroCount = CycleCount;
        _data.Save();
    }

    public void ClearSnapshot()
    {
        _data.Data.SavedPhase = TimerPhase.Idle;
        _data.Data.SavedRemainingSeconds = 0;
        _data.Data.SavedTotalSeconds = 0;
        _data.Data.SavedAt = null;
        _data.Save();
    }

    /// <summary>启动时恢复上次未完成的计时（以暂停态呈现）。</summary>
    public bool TryRestoreSnapshot()
    {
        var d = _data.Data;
        if (d.SavedPhase == TimerPhase.Idle || d.SavedRemainingSeconds <= 0 || d.SavedAt is null)
        {
            return false;
        }

        var elapsed = (int)(DateTime.Now - d.SavedAt.Value).TotalSeconds;
        var remaining = d.SavedRemainingSeconds - elapsed;
        if (remaining <= 0)
        {
            ClearSnapshot();
            return false;
        }

        _timer.Stop();
        Phase = d.SavedPhase;
        TotalSeconds = d.SavedTotalSeconds > 0 ? d.SavedTotalSeconds : GetPhaseLength(Phase);
        RemainingSeconds = remaining;
        State = TimerState.Paused;
        CycleCount = d.CyclePomodoroCount;
        RaiseStateProps();
        return true;
    }
}
