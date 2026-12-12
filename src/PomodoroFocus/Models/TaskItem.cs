namespace PomodoroFocus.Models;

/// <summary>一个待办任务。</summary>
public sealed class TaskItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;

    /// <summary>预估需要的番茄数。</summary>
    public int EstimatedPomodoros { get; set; } = 1;

    /// <summary>该任务已完成的番茄数。</summary>
    public int CompletedPomodoros { get; set; }

    public bool IsDone { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? CompletedAt { get; set; }
}
