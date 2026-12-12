using System.Runtime.InteropServices;
using static PomodoroFocus.Services.NativeMethods;

namespace PomodoroFocus.Services;

/// <summary>系统托盘图标：气泡通知、右键菜单、全局热键、窗口置顶与任务栏闪烁。</summary>
public sealed class TrayIconService : IDisposable
{
    private const int HotkeyToggle = 1;
    private const int HotkeySkip = 2;
    private const int HotkeyReset = 3;

    private const uint VkP = 0x50;
    private const uint VkS = 0x53;
    private const uint VkR = 0x52;

    private IntPtr _hWnd;
    private IntPtr _oldWndProc;
    private IntPtr _hIcon;
    private bool _iconOwned;
    private bool _added;
    private bool _hotkeysRegistered;
    private WndProc? _newWndProc;

    public event Action? TrayLeftClick;
    public event Action? ShowRequested;
    public event Action? ToggleRequested;
    public event Action? SkipRequested;
    public event Action? ResetRequested;
    public event Action? ExitRequested;

    public void Initialize(IntPtr hWnd)
    {
        _hWnd = hWnd;

        _newWndProc = CustomWndProc;
        _oldWndProc = SetWindowLongPtrW(_hWnd, GWLP_WNDPROC,
            Marshal.GetFunctionPointerForDelegate(_newWndProc));

        _hIcon = LoadIcon();
        AddIcon();
    }

    private IntPtr LoadIcon()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "app.ico");
        if (File.Exists(path))
        {
            var handle = LoadImageW(IntPtr.Zero, path, IMAGE_ICON, 0, 0,
                LR_LOADFROMFILE | LR_DEFAULTSIZE);
            if (handle != IntPtr.Zero)
            {
                _iconOwned = true;
                return handle;
            }
        }
        // 兜底：使用 shell32 内置应用图标（非自有资源，不销毁）
        return ExtractIconW(IntPtr.Zero, "shell32.dll", 0);
    }

    private NOTIFYICONDATAW BuildIconData() => new()
    {
        cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = _hWnd,
        uID = 1,
        uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP,
        uCallbackMessage = WM_TRAY,
        hIcon = _hIcon,
        szTip = Fill("专注番茄钟", 128),
        szInfo = new char[256],
        szInfoTitle = new char[64],
        guidItem = new byte[16]
    };

    private static char[] Fill(string text, int size)
    {
        var arr = new char[size];
        var len = Math.Min(text.Length, size - 1);
        text.CopyTo(0, arr, 0, len);
        return arr;
    }

    private void AddIcon()
    {
        var data = BuildIconData();
        _added = Shell_NotifyIconW(NIM_ADD, ref data);
    }

    /// <summary>弹出托盘气泡通知。</summary>
    public void ShowBalloon(string title, string message, bool warning = false)
    {
        if (!_added)
        {
            return;
        }

        var data = BuildIconData();
        data.uFlags |= NIF_INFO;
        data.szInfo = Fill(message, 256);
        data.szInfoTitle = Fill(title, 64);
        data.dwInfoFlags = warning ? (uint)NIIF_WARNING : (uint)NIIF_INFO;
        Shell_NotifyIconW(NIM_MODIFY, ref data);
    }

    public void UpdateTooltip(string text)
    {
        if (!_added)
        {
            return;
        }
        var data = BuildIconData();
        data.szTip = Fill(text, 128);
        Shell_NotifyIconW(NIM_MODIFY, ref data);
    }

    public void RegisterHotkeys()
    {
        if (_hotkeysRegistered || _hWnd == IntPtr.Zero)
        {
            return;
        }

        var modifiers = (uint)(MOD_CONTROL | MOD_ALT | MOD_NOREPEAT);
        _hotkeysRegistered =
            RegisterHotKey(_hWnd, HotkeyToggle, modifiers, VkP) &&
            RegisterHotKey(_hWnd, HotkeySkip, modifiers, VkS) &&
            RegisterHotKey(_hWnd, HotkeyReset, modifiers, VkR);
    }

    public void UnregisterHotkeys()
    {
        if (!_hotkeysRegistered)
        {
            return;
        }
        UnregisterHotKey(_hWnd, HotkeyToggle);
        UnregisterHotKey(_hWnd, HotkeySkip);
        UnregisterHotKey(_hWnd, HotkeyReset);
        _hotkeysRegistered = false;
    }

    /// <summary>切换窗口置顶。</summary>
    public void SetTopmost(bool topmost)
    {
        if (_hWnd == IntPtr.Zero)
        {
            return;
        }
        SetWindowPos(_hWnd,
            topmost ? HWND_TOPMOST : HWND_NOTOPMOST,
            0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
    }

    /// <summary>闪烁任务栏图标提醒用户。</summary>
    public void FlashTaskbar()
    {
        if (_hWnd == IntPtr.Zero)
        {
            return;
        }
        var info = new FLASHWINFO
        {
            cbSize = (uint)Marshal.SizeOf<FLASHWINFO>(),
            hwnd = _hWnd,
            dwFlags = FLASHW_ALL | FLASHW_TIMERNOFG,
            uCount = 3,
            dwTimeout = 0
        };
        FlashWindowEx(ref info);
    }

    private IntPtr CustomWndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case WM_HOTKEY:
                HandleHotKey((int)wParam);
                return IntPtr.Zero;

            case WM_TRAY:
                HandleTrayCallback((int)(lParam.ToInt64() & 0xFFFF));
                return IntPtr.Zero;
        }

        return CallWindowProcW(_oldWndProc, hWnd, msg, wParam, lParam);
    }

    private void HandleHotKey(int id)
    {
        switch (id)
        {
            case HotkeyToggle: ToggleRequested?.Invoke(); break;
            case HotkeySkip: SkipRequested?.Invoke(); break;
            case HotkeyReset: ResetRequested?.Invoke(); break;
        }
    }

    private void HandleTrayCallback(int mouseMsg)
    {
        switch (mouseMsg)
        {
            case WM_LBUTTONUP:
            case WM_CONTEXTMENU:
                TrayLeftClick?.Invoke();
                break;

            case WM_RBUTTONUP:
                ShowContextMenu();
                break;
        }
    }

    private void ShowContextMenu()
    {
        var menu = CreatePopupMenu();
        try
        {
            AppendMenuW(menu, MF_STRING, IDM_TRAY_SHOW, "打开主窗口");
            AppendMenuW(menu, MF_STRING, IDM_TRAY_TOGGLE, "开始 / 暂停");
            AppendMenuW(menu, MF_SEPARATOR, 0, string.Empty);
            AppendMenuW(menu, MF_STRING, IDM_TRAY_EXIT, "退出");

            GetCursorPos(out var pt);
            SetForegroundWindow(_hWnd);
            var command = TrackPopupMenuEx(menu,
                TPM_RETURNCMD | TPM_RIGHTBUTTON | TPM_BOTTOMALIGN,
                pt.X, pt.Y, _hWnd, IntPtr.Zero);

            switch (command)
            {
                case IDM_TRAY_SHOW: ShowRequested?.Invoke(); break;
                case IDM_TRAY_TOGGLE: ToggleRequested?.Invoke(); break;
                case IDM_TRAY_EXIT: ExitRequested?.Invoke(); break;
            }
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    public void Dispose()
    {
        UnregisterHotkeys();

        if (_added)
        {
            var data = BuildIconData();
            Shell_NotifyIconW(NIM_DELETE, ref data);
            _added = false;
        }

        if (_oldWndProc != IntPtr.Zero)
        {
            SetWindowLongPtrW(_hWnd, GWLP_WNDPROC, _oldWndProc);
            _oldWndProc = IntPtr.Zero;
        }

        if (_iconOwned && _hIcon != IntPtr.Zero)
        {
            DestroyIcon(_hIcon);
            _hIcon = IntPtr.Zero;
        }
    }
}
