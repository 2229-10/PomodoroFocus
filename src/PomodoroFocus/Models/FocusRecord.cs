namespace PomodoroFocus.Models;

/// <summary>一次完成的专注记录。</summary>
public sealed class FocusRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>完成时刻。</summary>
    public DateTime FinishedAt { get; set; } = DateTime.Now;

    /// <summary>本次专注时长（分钟）。</summary>
    public int DurationMinutes { get; set; }

    /// <summary>关联任务 Id（可为空）。</summary>
    public Guid? TaskId { get; set; }

    /// <summary>关联任务名称快照。</summary>
    public string TaskTitle { get; set; } = string.Empty;
}
