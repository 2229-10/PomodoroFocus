using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using PomodoroFocus.Services;
using PomodoroFocus.ViewModels;
using PomodoroFocus.Views;
using Windows.Graphics;
using WinRT.Interop;

namespace PomodoroFocus;

/// <summary>主窗口：导航外壳、显隐与迷你模式。</summary>
public sealed partial class MainWindow : Window
{
    public static MainWindow? Instance { get; private set; }

    private bool _isMiniMode;
    private SizeInt32 _normalSize = new(1100, 740);

    public bool IsVisible { get; private set; } = true;

    public FrameworkElement RootElement => RootGrid;

    public MainWindow()
    {
        InitializeComponent();
        Instance = this;
        Closed += OnClosed;
    }

    public void Setup(MainViewModel vm)
    {
        RootGrid.DataContext = vm;
        ContentFrame.Navigate(typeof(TimerPage));
        try
        {
            AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico"));
        }
        catch { /* 图标设置失败不影响运行 */ }

        ResizeTo(1100, 740);
        AppWindow.Changed += OnAppWindowChanged;
    }

    private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (!args.DidSizeChange || _isMiniMode)
        {
            return;
        }
        var hwnd = WindowNative.GetWindowHandle(this);
        var scale = NativeMethods.GetDpiForWindow(hwnd) / 96.0;
        var minW = (int)(900 * scale);
        var minH = (int)(620 * scale);
        var size = AppWindow.Size;
        if (size.Width < minW || size.Height < minH)
        {
            AppWindow.Resize(new SizeInt32(Math.Max(size.Width, minW), Math.Max(size.Height, minH)));
        }
    }

    private void Nav_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item || item.Tag is not string tag)
        {
            return;
        }

        var pageType = tag switch
        {
            "tasks" => typeof(TasksPage),
            "stats" => typeof(StatsPage),
            "settings" => typeof(SettingsPage),
            _ => typeof(TimerPage)
        };

        if (ContentFrame.CurrentSourcePageType != pageType)
        {
            ContentFrame.Navigate(pageType);
        }
    }

    public void ShowWindow()
    {
        if (_isMiniMode)
        {
            ExitMiniMode();
        }
        AppWindow.Show();
        IsVisible = true;
        Activate();
    }

    public void HideWindow()
    {
        AppWindow.Hide();
        IsVisible = false;
    }

    public void ToggleMiniMode()
    {
        if (_isMiniMode)
        {
            ExitMiniMode();
        }
        else
        {
            EnterMiniMode();
        }
    }

    private void EnterMiniMode()
    {
        _normalSize = AppWindow.Size;
        _isMiniMode = true;
        ResizeTo(380, 460);
    }

    private void ExitMiniMode()
    {
        _isMiniMode = false;
        AppWindow.Resize(_normalSize);
    }

    private void ResizeTo(int width, int height)
    {
        var hwnd = WindowNative.GetWindowHandle(this);
        var dpi = NativeMethods.GetDpiForWindow(hwnd);
        var scale = dpi / 96.0;
        AppWindow.Resize(new SizeInt32((int)(width * scale), (int)(height * scale)));
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        if (App.Current.OnCloseRequested())
        {
            args.Handled = true;
        }
    }
}
