using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using PomodoroFocus.Models;
using Windows.UI.ViewManagement;

namespace PomodoroFocus.Services;

/// <summary>管理浅色/深色/跟随系统主题。</summary>
public sealed class ThemeService
{
    private FrameworkElement? _root;
    private AppThemeMode _mode = AppThemeMode.System;
    private readonly UISettings _uiSettings = new();

    public void Initialize(FrameworkElement root, AppThemeMode mode)
    {
        _root = root;
        _uiSettings.ColorValuesChanged += OnSystemColorChanged;
        Apply(mode);
    }

    public void Apply(AppThemeMode mode)
    {
        _mode = mode;
        if (_root is null)
        {
            return;
        }

        _root.RequestedTheme = mode switch
        {
            AppThemeMode.Light => ElementTheme.Light,
            AppThemeMode.Dark => ElementTheme.Dark,
            _ => IsSystemDark() ? ElementTheme.Dark : ElementTheme.Light
        };
    }

    private void OnSystemColorChanged(UISettings sender, object args)
    {
        if (_mode == AppThemeMode.System)
        {
            Apply(AppThemeMode.System);
        }
    }

    private bool IsSystemDark()
    {
        try
        {
            var foreground = _uiSettings.GetColorValue(UIColorType.Foreground);
            // 前景色偏亮说明背景为深色
            return foreground.R > 128;
        }
        catch
        {
            return false;
        }
    }
}
