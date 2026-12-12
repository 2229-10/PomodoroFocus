using PomodoroFocus.Models;

namespace PomodoroFocus.Services;

/// <summary>单日统计条目（供近 7 天图表使用）。</summary>
public sealed record DailyStat(DateTime Date, int Count, int Minutes);

/// <summary>统一管理任务、专注记录、设置与持久化。</summary>
public sealed class DataService
{
    private readonly JsonStorage _storage;

    public DataService(JsonStorage storage)
    {
        _storage = storage;
        Data = _storage.Load();
    }

    public AppData Data { get; private set; }

    public AppSettings Settings => Data.Settings;

    public TaskItem? CurrentTask =>
        Data.Tasks.FirstOrDefault(t => t.Id == Data.CurrentTaskId && !t.IsDone);

    public event Action? DataChanged;

    public void Save()
    {
        _storage.Save(Data);
        DataChanged?.Invoke();
    }

    /// <summary>导入新数据（替换当前全部数据）。</summary>
    public bool ReplaceAll(AppData imported)
    {
        Data = imported;
        _storage.Save(Data);
        DataChanged?.Invoke();
        return true;
    }

    public bool ExportTo(string path) => _storage.ExportTo(path, Data);

    public AppData? ImportFrom(string path) => _storage.ImportFrom(path);

    // —— 任务管理 ——

    public TaskItem AddTask(string title, int estimatedPomodoros)
    {
        var task = new TaskItem
        {
            Title = title.Trim(),
            EstimatedPomodoros = Math.Clamp(estimatedPomodoros, 1, 99)
        };
        Data.Tasks.Add(task);
        Data.CurrentTaskId ??= task.Id;
        Save();
        return task;
    }

    public void UpdateTask(TaskItem task, string title, int estimatedPomodoros)
    {
        task.Title = title.Trim();
        task.EstimatedPomodoros = Math.Clamp(estimatedPomodoros, 1, 99);
        Save();
    }

    public void ToggleTaskDone(TaskItem task)
    {
        task.IsDone = !task.IsDone;
        task.CompletedAt = task.IsDone ? DateTime.Now : null;
        if (task.IsDone && Data.CurrentTaskId == task.Id)
        {
            Data.CurrentTaskId = Data.Tasks.FirstOrDefault(t => !t.IsDone)?.Id;
        }
        Save();
    }

    public void DeleteTask(Guid id)
    {
        Data.Tasks.RemoveAll(t => t.Id == id);
        if (Data.CurrentTaskId == id)
        {
            Data.CurrentTaskId = Data.Tasks.FirstOrDefault(t => !t.IsDone)?.Id;
        }
        Save();
    }

    public void SelectTask(Guid id)
    {
        Data.CurrentTaskId = id;
        Save();
    }

    // —— 专注记录 ——

    public FocusRecord AddFocusRecord(int durationMinutes)
    {
        var task = CurrentTask;
        var record = new FocusRecord
        {
            DurationMinutes = durationMinutes,
            TaskId = task?.Id,
            TaskTitle = task?.Title ?? string.Empty
        };
        Data.Records.Add(record);

        if (task is not null)
        {
            task.CompletedPomodoros++;
        }

        Save();
        return record;
    }

    public void ClearRecords()
    {
        Data.Records.Clear();
        foreach (var t in Data.Tasks)
        {
            t.CompletedPomodoros = 0;
        }
        Save();
    }

    // —— 统计 ——

    public int GetCountBetween(DateTime start, DateTime end) =>
        Data.Records.Count(r => r.FinishedAt >= start && r.FinishedAt < end);

    public int GetMinutesBetween(DateTime start, DateTime end) =>
        Data.Records.Where(r => r.FinishedAt >= start && r.FinishedAt < end)
                    .Sum(r => r.DurationMinutes);

    public int TodayCount => GetCountBetween(DateTime.Today, DateTime.Today.AddDays(1));

    public int TodayMinutes => GetMinutesBetween(DateTime.Today, DateTime.Today.AddDays(1));

    public int WeekCount
    {
        get
        {
            var start = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
            return GetCountBetween(start, start.AddDays(7));
        }
    }

    public int TotalCount => Data.Records.Count;

    public int TotalMinutes => Data.Records.Sum(r => r.DurationMinutes);

    public int DoneTaskCount => Data.Tasks.Count(t => t.IsDone);

    /// <summary>连续打卡天数：今天有记录则从今天算，否则从昨天往前算仍保持连续。</summary>
    public int CurrentStreak
    {
        get
        {
            var days = Data.Records
                .Select(r => r.FinishedAt.Date)
                .Distinct()
                .ToHashSet();

        var cursor = days.Contains(DateTime.Today) ? DateTime.Today : DateTime.Today.AddDays(-1);
        var streak = 0;
        while (days.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }
            return streak;
        }
    }

    /// <summary>近 7 天每日番茄数（按日期升序）。</summary>
    public List<DailyStat> GetLast7Days()
    {
        var result = new List<DailyStat>(7);
        for (var i = 6; i >= 0; i--)
        {
            var day = DateTime.Today.AddDays(-i);
            var next = day.AddDays(1);
            var records = Data.Records.Where(r => r.FinishedAt >= day && r.FinishedAt < next).ToList();
            result.Add(new DailyStat(
                day,
                records.Count,
                records.Sum(r => r.DurationMinutes)));
        }
        return result;
    }
}
