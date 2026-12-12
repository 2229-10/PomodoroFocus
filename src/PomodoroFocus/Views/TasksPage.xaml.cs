using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using PomodoroFocus.Models;
using PomodoroFocus.ViewModels;
using Windows.System;

namespace PomodoroFocus.Views;

/// <summary>任务页：新增、选择、完成、编辑、删除任务。</summary>
public sealed partial class TasksPage : Page
{
    public TasksPage()
    {
        InitializeComponent();
        DataContext = App.Current.Vm;
    }

    private MainViewModel Vm => (MainViewModel)DataContext;

    private TaskItem? FindTask(object tag) =>
        tag is Guid id ? Vm.Tasks.Tasks.FirstOrDefault(t => t.Id == id) : null;

    private void TitleBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            SubmitNewTask();
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e) => SubmitNewTask();

    private void SubmitNewTask()
    {
        var title = TitleBox.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(title))
        {
            TitleBox.Focus(FocusState.Programmatic);
            return;
        }

        Vm.Tasks.NewTaskTitle = title;
        Vm.Tasks.NewTaskEstimate = Math.Clamp((int)Math.Round(EstimateBox.Value), 1, 20);
        Vm.Tasks.AddTaskCommand.Execute(null);
        TitleBox.Text = string.Empty;
        EstimateBox.Value = 1;
        TitleBox.Focus(FocusState.Programmatic);
    }

    private void Radio_Loaded(object sender, RoutedEventArgs e)
    {
        var radio = (RadioButton)sender;
        if (radio.Tag is Guid id)
        {
            radio.IsChecked = id == Vm.Tasks.CurrentTaskId;
        }
    }

    private void Radio_Checked(object sender, RoutedEventArgs e)
    {
        var radio = (RadioButton)sender;
        if (radio.Tag is Guid id)
        {
            var task = FindTask(id);
            if (task is not null && !task.IsDone)
            {
                Vm.Tasks.SelectCommand.Execute(task);
            }
        }
    }

    private void Done_Click(object sender, RoutedEventArgs e)
    {
        if (FindTask(((Button)sender).Tag) is { } task)
        {
            Vm.Tasks.ToggleDoneCommand.Execute(task);
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (FindTask(((Button)sender).Tag) is not { } task)
        {
            return;
        }
        _ = ConfirmDeleteAsync(task);
    }

    private async Task ConfirmDeleteAsync(TaskItem task)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "删除任务",
            Content = $"确定删除任务“{task.Title}”吗？此操作不可撤销。",
            PrimaryButtonText = "删除",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Close
        };
        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            Vm.Tasks.DeleteCommand.Execute(task);
        }
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (FindTask(((Button)sender).Tag) is { } task)
        {
            _ = ShowEditDialogAsync(task);
        }
    }

    private async Task ShowEditDialogAsync(TaskItem task)
    {
        var titleBox = new TextBox
        {
            Text = task.Title,
            Header = "任务名称",
            MaxLength = 120
        };
        var estimateBox = new NumberBox
        {
            Header = "预估番茄数",
            Minimum = 1,
            Maximum = 20,
            Value = task.EstimatedPomodoros,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact,
            Margin = new Thickness(0, 12, 0, 0)
        };
        var panel = new StackPanel { Children = { titleBox, estimateBox } };

        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "编辑任务",
            Content = panel,
            PrimaryButtonText = "保存",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Primary
        };

        var result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(titleBox.Text))
        {
            Vm.Tasks.Edit(task, titleBox.Text, Math.Clamp((int)Math.Round(estimateBox.Value), 1, 20));
        }
    }
}
