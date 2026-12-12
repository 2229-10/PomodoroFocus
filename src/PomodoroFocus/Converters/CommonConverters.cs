using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using PomodoroFocus.Models;

namespace PomodoroFocus.Converters;

/// <summary>布尔值转 Visibility（参数 "Invert" 取反）。</summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var flag = value is bool b && b;
        if (parameter as string == "Invert")
        {
            flag = !flag;
        }
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        value is Visibility v && v == Visibility.Visible;
}

/// <summary>空引用/空字符串转 Visibility（非空显示；传 "Invert" 反之）。</summary>
public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var hasValue = value is string s ? !string.IsNullOrWhiteSpace(s) : value is not null;
        if (parameter as string == "Invert")
        {
            hasValue = !hasValue;
        }
        return hasValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>阶段转主题画刷，用于圆环与阶段标签配色。</summary>
public sealed class PhaseToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var phase = value as TimerPhase? ?? TimerPhase.Focus;
        var resourceKey = phase switch
        {
            TimerPhase.ShortBreak => "ShortBreakBrush",
            TimerPhase.LongBreak => "LongBreakBrush",
            _ => "FocusBrush"
        };

        if (Application.Current.Resources.TryGetValue(resourceKey, out var brush) && brush is Brush b)
        {
            return b;
        }
        return new SolidColorBrush(Windows.UI.Color.FromArgb(255, 239, 83, 80));
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>阶段转中文名称。</summary>
public sealed class PhaseToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value switch
        {
            TimerPhase.ShortBreak => "短休息",
            TimerPhase.LongBreak => "长休息",
            TimerPhase.Focus => "专注中",
            _ => "准备就绪"
        };

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>布尔值转透明度（true 完全不透明，false 半透明），用于选中态与进度点。</summary>
public sealed class BoolToOpacityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var flag = value is bool b && b;
        if (double.TryParse(parameter as string, out var inactive))
        {
            return flag ? 1.0d : inactive;
        }
        return flag ? 1.0d : 0.35d;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>枚举值与参数匹配时返回 1.0 不透明度，否则返回 0.4，用于阶段按钮选中态。</summary>
public sealed class EnumMatchOpacityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is not null && parameter is string s && value.ToString() == s ? 1.0d : 0.4d;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>枚举值转中文显示文本。</summary>
public sealed class EnumToTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) => value switch
    {
        RingtoneType.Chime => "清脆三音",
        RingtoneType.Bell => "悠扬钟声",
        RingtoneType.Digital => "数码蜂鸣",
        AppThemeMode.System => "跟随系统",
        AppThemeMode.Light => "浅色",
        AppThemeMode.Dark => "深色",
        _ => value?.ToString() ?? string.Empty
    };

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}

/// <summary>枚举相等判断（用于阶段切换按钮选中态）。</summary>
public sealed class EnumEqualsConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) =>
        value is not null && parameter is string s && value.ToString() == s;

    public object ConvertBack(object value, Type targetType, object parameter, string language) =>
        throw new NotSupportedException();
}
