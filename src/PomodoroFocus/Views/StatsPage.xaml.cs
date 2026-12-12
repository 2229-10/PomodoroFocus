using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PomodoroFocus.ViewModels;

namespace PomodoroFocus.Views;

/// <summary>统计页：每次进入页面刷新数据。</summary>
public sealed partial class StatsPage : Page
{
    public StatsPage()
    {
        InitializeComponent();
        DataContext = App.Current.Vm;
        Loaded += (_, _) => ((MainViewModel)DataContext).Stats.Refresh();
    }
}
