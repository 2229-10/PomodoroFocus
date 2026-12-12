using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PomodoroFocus.ViewModels;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace PomodoroFocus.Views;

/// <summary>设置页：表单直接绑定设置项，本类负责铃声试听与数据文件操作。</summary>
public sealed partial class SettingsPage : Page
{
    public SettingsPage()
    {
        InitializeComponent();
        DataContext = App.Current.Vm;
        Loaded += (_, _) =>
            DataPathText.Text = "数据文件位置：" + App.Current.Storage.DataFile;
    }

    private MainViewModel Vm => (MainViewModel)DataContext;

    private void TestSound_Click(object sender, RoutedEventArgs e)
    {
        Vm.Settings.TestSoundCommand.Execute(null);
    }

    private async void Export_Click(object sender, RoutedEventArgs e)
    {
        var picker = new FileSavePicker
        {
            SuggestedFileName = $"pomodoro-backup-{DateTime.Now:yyyyMMdd}",
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary
        };
        picker.FileTypeChoices.Add("JSON 数据文件", [".json"]);
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(MainWindow.Instance!));

        var file = await picker.PickSaveFileAsync();
        if (file is null)
        {
            return;
        }

        var ok = App.Current.Data.ExportTo(file.Path);
        await ShowInfoDialog(ok ? "导出成功" : "导出失败",
            ok ? "数据已导出到：" + file.Path : "无法写入目标文件，请更换位置后重试。");
    }

    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        var confirm = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "导入数据",
            Content = "导入将覆盖当前全部设置、任务与专注记录，建议先导出备份。是否继续？",
            PrimaryButtonText = "选择文件",
            CloseButtonText = "取消"
        };
        if (await confirm.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary
        };
        picker.FileTypeFilter.Add(".json");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(MainWindow.Instance!));

        var file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            return;
        }

        var imported = App.Current.Data.ImportFrom(file.Path);
        if (imported is null)
        {
            await ShowInfoDialog("导入失败", "文件格式无法识别或已损坏，请选择本应用导出的 JSON 备份。");
            return;
        }

        App.Current.Data.ReplaceAll(imported);
        Vm.Settings.RefreshAll();
        Vm.Engine.ApplySettings();
        App.Current.ApplyExternalSettings();
        Vm.RefreshAll();
        await ShowInfoDialog("导入成功", "数据已恢复，新设置已即时生效。");
    }

    private async void Clear_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "清空专注记录",
            Content = "将删除全部历史专注记录，并把任务上的已完成番茄数归零（任务本身保留）。确定继续？",
            PrimaryButtonText = "清空",
            CloseButtonText = "取消",
            DefaultButton = ContentDialogButton.Close
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            App.Current.Data.ClearRecords();
            Vm.RefreshAll();
            await ShowInfoDialog("已完成", "专注记录已清空。");
        }
    }

    private async Task ShowInfoDialog(string title, string content)
    {
        await new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = title,
            Content = content,
            CloseButtonText = "知道了"
        }.ShowAsync();
    }
}
