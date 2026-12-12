namespace PomodoroFocus.Models;

/// <summary>应用全部可持久化设置。</summary>
public sealed class AppSettings
{
    /// <summary>专注时长（分钟）。</summary>
    public int FocusMinutes { get; set; } = 25;

    /// <summary>短休息时长（分钟）。</summary>
    public int ShortBreakMinutes { get; set; } = 5;

    /// <summary>长休息时长（分钟）。</summary>
    public int LongBreakMinutes { get; set; } = 15;

    /// <summary>每完成多少个番茄后进入长休息。</summary>
    public int LongBreakInterval { get; set; } = 4;

    /// <summary>每日番茄目标个数。</summary>
    public int DailyGoal { get; set; } = 8;

    /// <summary>专注结束后自动开始休息。</summary>
    public bool AutoStartBreak { get; set; } = true;

    /// <summary>休息结束后自动开始下一轮专注。</summary>
    public bool AutoStartFocus { get; set; } = false;

    /// <summary>阶段结束时播放提示音。</summary>
    public bool SoundEnabled { get; set; } = true;

    /// <summary>提示铃声类型。</summary>
    public RingtoneType Ringtone { get; set; } = RingtoneType.Chime;

    /// <summary>音量（0-100）。</summary>
    public int Volume { get; set; } = 80;

    /// <summary>阶段结束时弹出系统通知。</summary>
    public bool NotificationEnabled { get; set; } = true;

    /// <summary>启用全局快捷键。</summary>
    public bool GlobalHotkeyEnabled { get; set; } = true;

    /// <summary>关闭窗口时最小化到托盘而不是退出。</summary>
    public bool CloseToTray { get; set; } = true;

    /// <summary>启动时自动最小化到托盘。</summary>
    public bool StartMinimized { get; set; } = false;

    /// <summary>窗口始终置顶。</summary>
    public bool AlwaysOnTop { get; set; } = false;

    /// <summary>主题模式。</summary>
    public AppThemeMode ThemeMode { get; set; } = AppThemeMode.System;
}
