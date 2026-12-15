using System.Windows;
using System.Windows.Threading;

namespace HangRuiBendApp;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clockTimer;

    public MainWindow()
    {
        InitializeComponent();

        UpdateClock();
        _clockTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _clockTimer.Tick += OnClockTick;
        _clockTimer.Start();

        Unloaded += OnUnloaded;
    }

    private void OnClockTick(object? sender, System.EventArgs e)
    {
        UpdateClock();
    }

    private void UpdateClock()
    {
        ClockTextBlock.Text = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss");
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _clockTimer.Stop();
        _clockTimer.Tick -= OnClockTick;
        Unloaded -= OnUnloaded;
    }
}
