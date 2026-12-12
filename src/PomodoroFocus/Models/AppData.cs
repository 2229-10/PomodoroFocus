namespace PomodoroFocus.Models;

/// <summary>聚合持久化数据（序列化为单个 JSON 文件）。</summary>
public sealed class AppData
{
    public AppSettings Settings { get; set; } = new();

    public List<TaskItem> Tasks { get; set; } = [];

    public List<FocusRecord> Records { get; set; } = [];

    /// <summary>当前选中任务 Id。</summary>
    public Guid? CurrentTaskId { get; set; }

    // —— 计时快照：应用意外关闭后可恢复未完成的计时 ——

    public TimerPhase SavedPhase { get; set; } = TimerPhase.Idle;

    public int SavedRemainingSeconds { get; set; }

    public int SavedTotalSeconds { get; set; }

    /// <summary>本轮工作周期内已完成的番茄数（用于决定长休息）。</summary>
    public int CyclePomodoroCount { get; set; }

    public DateTime? SavedAt { get; set; }
}
