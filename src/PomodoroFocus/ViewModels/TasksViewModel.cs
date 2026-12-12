using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PomodoroFocus.Models;
using PomodoroFocus.Services;

namespace PomodoroFocus.ViewModels;

/// <summary>任务页视图模型。</summary>
public sealed partial class TasksViewModel : ObservableObject
{
    private readonly DataService _data;

    public TasksViewModel(DataService data)
    {
        _data = data;
        Reload();
    }

    public ObservableCollection<TaskItem> Tasks { get; } = [];

    [ObservableProperty]
    private string _newTaskTitle = string.Empty;

    [ObservableProperty]
    private int _newTaskEstimate = 1;

    [ObservableProperty]
    private Guid? _currentTaskId;

    [ObservableProperty]
    private bool _hasTasks;

    public Guid? FallbackCurrentId => _data.Data.CurrentTaskId;

    public void Reload()
    {
        CurrentTaskId = _data.Data.CurrentTaskId;
        Tasks.Clear();
        // 未完成在前，完成项沉底，组内按创建时间升序
        foreach (var task in _data.Data.Tasks
                     .OrderBy(t => t.IsDone)
                     .ThenBy(t => t.CreatedAt))
        {
            Tasks.Add(task);
        }
        HasTasks = Tasks.Count > 0;
    }

    [RelayCommand]
    private void AddTask()
    {
        if (string.IsNullOrWhiteSpace(NewTaskTitle))
        {
            return;
        }
        _data.AddTask(NewTaskTitle, NewTaskEstimate);
        NewTaskTitle = string.Empty;
        NewTaskEstimate = 1;
        Reload();
    }

    [RelayCommand]
    private void Select(TaskItem task)
    {
        if (!task.IsDone)
        {
            _data.SelectTask(task.Id);
            Reload();
        }
    }

    [RelayCommand]
    private void ToggleDone(TaskItem task)
    {
        _data.ToggleTaskDone(task);
        Reload();
    }

    [RelayCommand]
    private void Delete(TaskItem task)
    {
        _data.DeleteTask(task.Id);
        Reload();
    }

    public void Edit(TaskItem task, string title, int estimate)
    {
        _data.UpdateTask(task, title, estimate);
        Reload();
    }
}
