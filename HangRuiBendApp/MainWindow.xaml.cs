using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using HangRuiBendApp.ViewModels;

namespace HangRuiBendApp;

/// <summary>
/// 主窗口：承载顶部状态条、弯管模式选择与实时时钟等全局界面元素。
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>时钟计时器，每秒刷新一次时间显示。</summary>
    private readonly DispatcherTimer _clockTimer;

    /// <summary>是否临时屏蔽弯管模式选择事件（用于手动处理下拉项点击）。</summary>
    private bool _suppressBendModeSelectionChanged;

    /// <summary>创建主窗口：初始化界面并启动时钟刷新。</summary>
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

    /// <summary>
    /// 弯管模式下拉框选择变化事件：把选中的模式应用到 ViewModel。
    /// </summary>
    /// <param name="sender">事件发送方（下拉框）。</param>
    /// <param name="e">选择变化参数。</param>
    private void BendModeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressBendModeSelectionChanged)
        {
            return;
        }

        if (DataContext is MainWindowViewModel viewModel && BendModeComboBox.SelectedItem is string mode)
        {
            viewModel.ApplyBendMode(mode);
        }
    }

    /// <summary>
    /// 弯管模式下拉项鼠标抬起事件：手动处理选择并收起下拉框，避免重复触发。
    /// </summary>
    /// <param name="sender">事件发送方（下拉项）。</param>
    /// <param name="e">鼠标事件参数。</param>
    private void BendModeComboBoxItem_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not ComboBoxItem item || item.DataContext is not string mode)
        {
            return;
        }

        e.Handled = true;
        BendModeComboBox.IsDropDownOpen = false;
        _suppressBendModeSelectionChanged = true;
        try
        {
            if (DataContext is MainWindowViewModel viewModel)
            {
                viewModel.ApplyBendMode(mode);
            }
        }
        finally
        {
            _suppressBendModeSelectionChanged = false;
        }
    }

    /// <summary>时钟计时回调：刷新时间显示。</summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">事件参数。</param>
    private void OnClockTick(object? sender, System.EventArgs e)
    {
        UpdateClock();
    }

    /// <summary>把当前时间写入时钟文本控件。</summary>
    private void UpdateClock()
    {
        ClockTextBlock.Text = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss");
    }

    /// <summary>
    /// 窗口卸载事件：停止计时器并解除事件订阅，避免资源泄漏。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">路由事件参数。</param>
    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _clockTimer.Stop();
        _clockTimer.Tick -= OnClockTick;
        Unloaded -= OnUnloaded;
    }
}
