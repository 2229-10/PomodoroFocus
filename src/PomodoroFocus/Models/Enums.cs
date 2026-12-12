namespace PomodoroFocus.Models;

/// <summary>计时器所处阶段。</summary>
public enum TimerPhase
{
    Idle,
    Focus,
    ShortBreak,
    LongBreak
}

/// <summary>计时器运行状态。</summary>
public enum TimerState
{
    Stopped,
    Running,
    Paused
}

/// <summary>应用主题模式。</summary>
public enum AppThemeMode
{
    System,
    Light,
    Dark
}

/// <summary>提示铃声。</summary>
public enum RingtoneType
{
    Chime,
    Bell,
    Digital
}
