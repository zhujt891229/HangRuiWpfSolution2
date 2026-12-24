using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;

namespace HangRuiBendApp.Services;

/// <summary>
/// SunnyUI 风格的轻量提示实现：主窗口与模态弹窗之上显示一个不拦截输入的气泡，
/// 自动淡入淡出并定时消失，不阻塞当前操作。
/// </summary>
public sealed class TipsService : ITipsService
{
    private readonly Dispatcher _dispatcher;
    private Window? _tipWindow;
    private Border? _card;
    private TextBlock? _badge;
    private TextBlock? _message;
    private DispatcherTimer? _hideTimer;

    /// <summary>创建提示服务并绑定到当前 UI 线程。</summary>
    public TipsService()
    {
        _dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        if (Application.Current is not null)
        {
            Application.Current.Exit += OnApplicationExit;
        }
    }

    /// <inheritdoc />
    public void ShowSuccess(string message) => Show(message, "#16A34A", "#DCFCE7", "✓");

    /// <inheritdoc />
    public void ShowInfo(string message) => Show(message, "#2563EB", "#DBEAFE", "i");

    /// <inheritdoc />
    public void ShowWarning(string message) => Show(message, "#D97706", "#FEF3C7", "!");

    /// <inheritdoc />
    public void ShowError(string message) => Show(message, "#DC2626", "#FEE2E2", "✕");

    private void Show(string message, string accent, string badgeBackground, string badge)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        // 在点击发生的当下同步捕获鼠标屏幕坐标，避免异步排队时鼠标已移动。
        GetCursorPos(out var cursorPhysical);
        var cursorX = cursorPhysical.X;
        var cursorY = cursorPhysical.Y;

        _dispatcher.BeginInvoke(new Action(() =>
        {
            EnsureWindow();
            if (_tipWindow is null || _card is null || _badge is null || _message is null)
            {
                return;
            }

            _hideTimer?.Stop();
            _tipWindow.BeginAnimation(Window.OpacityProperty, null);

            _card.BorderBrush = new BrushConverter().ConvertFromString(accent) as Brush;
            _badge.Background = new BrushConverter().ConvertFromString(badgeBackground) as Brush;
            _badge.Foreground = new BrushConverter().ConvertFromString(accent) as Brush;
            _badge.Text = badge;
            _message.Text = LocalizationManager.Translate(message);

            _tipWindow.Opacity = 0;
            if (!_tipWindow.IsVisible)
            {
                _tipWindow.Show();
            }

            PositionNearCursor(cursorX, cursorY);

            var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180));
            _tipWindow.BeginAnimation(Window.OpacityProperty, fadeIn);

            _hideTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.4) };
            _hideTimer.Tick += (_, _) =>
            {
                _hideTimer.Stop();
                var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(260));
                fadeOut.Completed += (_, _) => _tipWindow?.Hide();
                _tipWindow?.BeginAnimation(Window.OpacityProperty, fadeOut);
            };
            _hideTimer.Start();
        }), DispatcherPriority.Render);
    }

    private void EnsureWindow()
    {
        if (_tipWindow is not null)
        {
            return;
        }

        _badge = new TextBlock
        {
            Width = 24,
            Height = 24,
            FontSize = 14,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _message = new TextBlock
        {
            FontSize = 14,
            Foreground = new SolidColorBrush(Color.FromRgb(0x1E, 0x29, 0x3B)),
            VerticalAlignment = VerticalAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 460
        };

        var badgeBorder = new Border
        {
            Width = 28,
            Height = 28,
            CornerRadius = new CornerRadius(14),
            Margin = new Thickness(0, 0, 10, 0),
            Child = _badge
        };

        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(badgeBorder);
        panel.Children.Add(_message);

        _card = new Border
        {
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x16, 0xA3, 0x4A)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(14, 10, 14, 10),
            Child = panel,
            Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 14,
                ShadowDepth = 2,
                Opacity = 0.18,
                Color = Colors.Black
            }
        };

        var mainWindow = Application.Current?.MainWindow;
        if (mainWindow is not null)
        {
            mainWindow.Closed += OnMainWindowClosed;
        }

        _tipWindow = new Window
        {
            Owner = mainWindow,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            IsHitTestVisible = false,
            Focusable = false,
            SizeToContent = SizeToContent.WidthAndHeight,
            Content = _card
        };
    }

    /// <summary>
    /// 将浮窗定位到鼠标点击位置附近：默认在鼠标上方居中显示，
    /// 空间不足时改到下方，并限制在工作区内避免超出屏幕。
    /// </summary>
    /// <param name="cursorPhysicalX">鼠标物理屏幕 X 坐标。</param>
    /// <param name="cursorPhysicalY">鼠标物理屏幕 Y 坐标。</param>
    private void PositionNearCursor(int cursorPhysicalX, int cursorPhysicalY)
    {
        if (_tipWindow is null)
        {
            return;
        }

        // 物理像素换算为 WPF 设备无关像素。
        var dpi = VisualTreeHelper.GetDpi(_tipWindow);
        var cursorX = cursorPhysicalX / dpi.DpiScaleX;
        var cursorY = cursorPhysicalY / dpi.DpiScaleY;

        _tipWindow.UpdateLayout();
        var width = _tipWindow.ActualWidth;
        var height = _tipWindow.ActualHeight;

        var workArea = SystemParameters.WorkArea;
        var desiredLeft = cursorX - width / 2;
        var desiredTop = cursorY - height - 12;

        if (desiredTop < workArea.Top)
        {
            desiredTop = cursorY + 20;
        }

        var left = Math.Max(workArea.Left, Math.Min(desiredLeft, workArea.Right - width));
        var top = Math.Max(workArea.Top, Math.Min(desiredTop, workArea.Bottom - height));

        _tipWindow.Left = left;
        _tipWindow.Top = top;
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PhysicalPoint point);

    [StructLayout(LayoutKind.Sequential)]
    private struct PhysicalPoint
    {
        public int X;
        public int Y;
    }

    private void OnMainWindowClosed(object? sender, EventArgs e) => Cleanup();

    private void OnApplicationExit(object? sender, ExitEventArgs e) => Cleanup();

    /// <summary>停止计时器并关闭提示浮窗，避免残留窗口阻止应用退出。</summary>
    private void Cleanup()
    {
        _hideTimer?.Stop();
        _hideTimer = null;

        if (Application.Current?.MainWindow is not null)
        {
            Application.Current.MainWindow.Closed -= OnMainWindowClosed;
        }

        if (_tipWindow is not null)
        {
            _tipWindow.BeginAnimation(Window.OpacityProperty, null);
            _tipWindow.Close();
            _tipWindow = null;
        }
    }
}
