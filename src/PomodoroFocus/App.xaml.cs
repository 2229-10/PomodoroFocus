using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using PomodoroFocus.Services;
using PomodoroFocus.ViewModels;

namespace PomodoroFocus;

/// <summary>应用程序入口，负责组装服务与视图模型、管理生命周期。</summary>
public sealed partial class App : Application
{
    private MainWindow? _window;
    private bool _shutdownRequested;

    public JsonStorage Storage { get; private set; } = null!;
    public DataService Data { get; private set; } = null!;
    public SoundService Sound { get; private set; } = null!;
    public ThemeService Theme { get; private set; } = null!;
    public TrayIconService Tray { get; private set; } = null!;
    public PomodoroEngine Engine { get; private set; } = null!;
    public MainViewModel Vm { get; private set; } = null!;

    public static new App Current => (App)Application.Current;

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Storage = new JsonStorage();
        Data = new DataService(Storage);
        Sound = new SoundService();
        Theme = new ThemeService();
        Tray = new TrayIconService();

        _window = new MainWindow();

        var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(_window);
        var dispatcher = DispatcherQueue.GetForCurrentThread();
        Engine = new PomodoroEngine(Data, dispatcher);

        var timerVm = new TimerViewModel(Engine, Data);
        var tasksVm = new TasksViewModel(Data);
        var statsVm = new StatsViewModel(Data);
        var settingsVm = new SettingsViewModel(Data);
        Vm = new MainViewModel(Data, Engine, Sound, timerVm, tasksVm, statsVm, settingsVm);

        _window.Setup(Vm);

        Theme.Initialize(_window.RootElement, Data.Settings.ThemeMode);
        Tray.Initialize(hWnd);
        WireTray();
        ApplyHotkeySetting();
        Tray.SetTopmost(Data.Settings.AlwaysOnTop);

        Vm.NotifyRequested += OnNotifyRequested;
        settingsVm.SettingChanged += OnExternalSettingChanged;

        Engine.TryRestoreSnapshot();
        Vm.RefreshAll();

        if (Data.Settings.StartMinimized)
        {
            _window.HideWindow();
        }
        else
        {
            _window.ShowWindow();
        }
    }

    private void WireTray()
    {
        Tray.ShowRequested += () => _window?.ShowWindow();
        Tray.TrayLeftClick += () => _window?.ShowWindow();
        Tray.ToggleRequested += () => Vm.ToggleTimer();
        Tray.SkipRequested += () => Vm.SkipTimer();
        Tray.ResetRequested += () => Vm.ResetTimer();
        Tray.ExitRequested += Shutdown;
    }

    private void OnExternalSettingChanged(string key)
    {
        switch (key)
        {
            case "ThemeMode":
                Theme.Apply(Data.Settings.ThemeMode);
                break;
            case "GlobalHotkeyEnabled":
                ApplyHotkeySetting();
                break;
            case "AlwaysOnTop":
                Tray.SetTopmost(Data.Settings.AlwaysOnTop);
                break;
        }
    }

    /// <summary>数据导入后，按最新设置重新应用主题、热键与置顶。</summary>
    public void ApplyExternalSettings()
    {
        Theme.Apply(Data.Settings.ThemeMode);
        ApplyHotkeySetting();
        Tray.SetTopmost(Data.Settings.AlwaysOnTop);
    }

    private void ApplyHotkeySetting()
    {
        if (Data.Settings.GlobalHotkeyEnabled)
        {
            Tray.RegisterHotkeys();
        }
        else
        {
            Tray.UnregisterHotkeys();
        }
    }

    private void OnNotifyRequested(string title, string message, bool warning)
    {
        Tray.ShowBalloon(title, message, warning);
        if (_window is null || !_window.IsVisible)
        {
            Tray.FlashTaskbar();
        }
    }

    /// <summary>窗口关闭按钮被点击：根据设置最小化到托盘或退出。</summary>
    public bool OnCloseRequested()
    {
        if (Data.Settings.CloseToTray && !_shutdownRequested)
        {
            _window?.HideWindow();
            Tray.ShowBalloon("专注番茄钟仍在后台运行", "点击托盘图标可返回窗口，右键可退出。");
            return true; // 拦截关闭
        }
        return false;
    }

    public void Shutdown()
    {
        _shutdownRequested = true;
        try
        {
            Engine.SaveSnapshot();
            Tray.Dispose();
            Sound.Dispose();
        }
        catch { /* 忽略退出清理异常 */ }
        Exit();
    }

    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        // 记录异常后继续运行，避免单个页面错误导致整个应用闪退
        try
        {
            var log = Path.Combine(Storage.DataDirectory, "error.log");
            File.AppendAllText(log, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {e.Exception}\n\n");
        }
        catch { /* 忽略日志失败 */ }
        e.Handled = true;
    }
}
