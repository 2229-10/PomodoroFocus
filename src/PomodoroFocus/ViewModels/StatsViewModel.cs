using CommunityToolkit.Mvvm.ComponentModel;
using PomodoroFocus.Services;

namespace PomodoroFocus.ViewModels;

/// <summary>近 7 天柱状图条目。</summary>
public sealed partial class DayBar : ObservableObject
{
    [ObservableProperty]
    private string _weekday = string.Empty;

    [ObservableProperty]
    private string _dateText = string.Empty;

    [ObservableProperty]
    private int _count;

    [ObservableProperty]
    private double _heightPercent;

    [ObservableProperty]
    private double _barHeight;

    [ObservableProperty]
    private bool _isToday;
}

/// <summary>统计页视图模型。</summary>
public sealed partial class StatsViewModel : ObservableObject
{
    private readonly DataService _data;

    public StatsViewModel(DataService data) => _data = data;

    [ObservableProperty] private int _todayCount;
    [ObservableProperty] private int _todayMinutes;
    [ObservableProperty] private int _weekCount;
    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private int _totalMinutes;
    [ObservableProperty] private int _streak;
    [ObservableProperty] private int _doneTasks;
    [ObservableProperty] private int _dailyGoal;
    [ObservableProperty] private double _goalPercent;

    [ObservableProperty] private string _goalPercentText = "0%";
    [ObservableProperty] private string _goalText = string.Empty;
    [ObservableProperty] private string _totalHoursText = string.Empty;
    [ObservableProperty] private string _todayMinutesText = string.Empty;

    public System.Collections.ObjectModel.ObservableCollection<DayBar> Last7Days { get; } = [];

    public void Refresh()
    {
        TodayCount = _data.TodayCount;
        TodayMinutes = _data.TodayMinutes;
        WeekCount = _data.WeekCount;
        TotalCount = _data.TotalCount;
        TotalMinutes = _data.TotalMinutes;
        Streak = _data.CurrentStreak;
        DoneTasks = _data.DoneTaskCount;
        DailyGoal = Math.Max(1, _data.Settings.DailyGoal);
        GoalPercent = Math.Clamp((double)TodayCount / DailyGoal * 100, 0, 100);
        GoalPercentText = (int)Math.Round(GoalPercent) + "%";
        GoalText = $"{TodayCount} / {DailyGoal} 个番茄";
        TotalHoursText = FormatMinutes(TotalMinutes);
        TodayMinutesText = FormatMinutes(TodayMinutes);

        var stats = _data.GetLast7Days();
        var max = Math.Max(1, stats.Max(s => s.Count));
        Last7Days.Clear();
        foreach (var s in stats)
        {
            var percent = Math.Max(3, (double)s.Count / max * 100);
            Last7Days.Add(new DayBar
            {
                Weekday = s.Date.ToString("ddd"),
                DateText = s.Date.Month + "/" + s.Date.Day,
                Count = s.Count,
                HeightPercent = percent,
                BarHeight = percent * 1.7,
                IsToday = s.Date == DateTime.Today
            });
        }
    }

    public static string FormatMinutes(int minutes)
    {
        if (minutes < 60)
        {
            return $"{minutes} 分钟";
        }
        var h = minutes / 60;
        var m = minutes % 60;
        return m == 0 ? $"{h} 小时" : $"{h} 小时 {m} 分";
    }
}
