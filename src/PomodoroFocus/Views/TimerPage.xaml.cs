using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PomodoroFocus.Services;
using PomodoroFocus.ViewModels;

namespace PomodoroFocus.Views;

/// <summary>计时页：圆环进度随引擎 Progress 重绘。</summary>
public sealed partial class TimerPage : Page
{
    private const double RingSize = 280;
    private const double Stroke = 14;
    private const double Radius = (RingSize - Stroke) / 2;
    private const double Center = RingSize / 2;

    private PomodoroEngine? _engine;

    public TimerPage()
    {
        InitializeComponent();
        DataContext = App.Current.Vm;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private MainViewModel Vm => (MainViewModel)DataContext;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _engine = Vm.Engine;
        _engine.PropertyChanged += EngineOnPropertyChanged;
        UpdateArc(_engine.Progress);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_engine is not null)
        {
            _engine.PropertyChanged -= EngineOnPropertyChanged;
            _engine = null;
        }
    }

    private void EngineOnPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(PomodoroEngine.Progress)
            or nameof(PomodoroEngine.RemainingSeconds))
        {
            DispatcherQueue.TryEnqueue(() => UpdateArc(Vm.Engine.Progress));
        }
    }

    private void UpdateArc(double progress)
    {
        if (progress <= 0.001)
        {
            ProgressArc.Data = null;
            return;
        }

        var angle = Math.Min(progress, 1d) * 2 * Math.PI;
        var startX = Center;
        var startY = Center - Radius;
        var endX = Center + Radius * Math.Sin(angle);
        var endY = Center - Radius * Math.Cos(angle);
        var largeArc = angle > Math.PI;

        var figure = new PathFigure
        {
            StartPoint = new Windows.Foundation.Point(startX, startY),
            IsClosed = false
        };
        figure.Segments.Add(new ArcSegment
        {
            Point = new Windows.Foundation.Point(endX, endY),
            Size = new Windows.Foundation.Size(Radius, Radius),
            RotationAngle = 0,
            IsLargeArc = largeArc,
            SweepDirection = SweepDirection.Clockwise
        });

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        ProgressArc.Data = geometry;
    }

    private void MiniMode_Click(object sender, RoutedEventArgs e)
    {
        MainWindow.Instance?.ToggleMiniMode();
    }
}
