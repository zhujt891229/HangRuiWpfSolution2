using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;
using HangRuiBendApp.Modules.Bending;
using HangRuiBendApp.Services;
using HangRuiBendApp.ViewModels;
using Prism.DryIoc;
using Prism.Ioc;
using Prism.Modularity;

namespace HangRuiBendApp;

/// <summary>
/// 应用入口：基于 PrismApplication 完成依赖注入注册、模块加载、主窗口创建与全局异常处理。
/// </summary>
public partial class App : PrismApplication
{
    /// <summary>全局按钮登录拦截是否已完成注册。</summary>
    private static bool _loginGuardHooked;

    /// <summary>是否正在显示登录提示或登录窗口，避免递归拦截。</summary>
    private static bool _loginGuardActive;

    /// <summary>登录拦截使用的认证服务。</summary>
    private static IAuthService? _loginGuardAuthService;

    /// <summary>登录拦截使用的登录对话框服务。</summary>
    private static ILoginDialogService? _loginGuardLoginDialogService;

    /// <summary>登录拦截使用的操作日志服务。</summary>
    private static IOperationLogService? _loginGuardOperationLogService;

    /// <summary>
    /// 启动入口：注册全局未处理异常处理，再执行基类启动流程。
    /// </summary>
    /// <param name="e">启动参数。</param>
    protected override void OnStartup(StartupEventArgs e)
    {
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        Dispatcher.UnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        base.OnStartup(e);
    }

    /// <summary>
    /// 注册全局按钮拦截：未登录时点击任何按钮先提示登录。
    /// </summary>
    private void HookGlobalButtonLoginGuard()
    {
        if (_loginGuardHooked)
        {
            return;
        }

        _loginGuardAuthService = Container.Resolve<IAuthService>();
        _loginGuardLoginDialogService = Container.Resolve<ILoginDialogService>();
        _loginGuardOperationLogService = Container.Resolve<IOperationLogService>();

        EventManager.RegisterClassHandler(
            typeof(ButtonBase),
            UIElement.PreviewMouseDownEvent,
            new MouseButtonEventHandler(OnButtonPreviewMouseDown));
        EventManager.RegisterClassHandler(
            typeof(ButtonBase),
            UIElement.PreviewKeyDownEvent,
            new KeyEventHandler(OnButtonPreviewKeyDown));

        _loginGuardHooked = true;
    }

    /// <summary>
    /// 鼠标点击按钮时检查登录状态。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">鼠标事件参数。</param>
    private static void OnButtonPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (!ShouldBlockButton(e.OriginalSource as DependencyObject))
        {
            return;
        }

        e.Handled = true;
        ShowLoginPrompt();
    }

    /// <summary>
    /// 键盘激活按钮时检查登录状态。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">键盘事件参数。</param>
    private static void OnButtonPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Space)
            || !ShouldBlockButton(e.OriginalSource as DependencyObject))
        {
            return;
        }

        e.Handled = true;
        ShowLoginPrompt();
    }

    /// <summary>
    /// 判断当前按钮点击是否需要被登录拦截。
    /// </summary>
    /// <param name="source">事件源。</param>
    /// <returns>未登录且不在登录流程中返回 true。</returns>
    private static bool ShouldBlockButton(DependencyObject? source)
    {
        if (_loginGuardActive || _loginGuardAuthService?.CurrentUser is not null)
        {
            return false;
        }

        var button = FindAncestor<ButtonBase>(source);
        if (button is null || IsLoginButton(button))
        {
            return false;
        }

        var window = FindAncestor<Window>(source);
        if (window is not null && !ReferenceEquals(window, Application.Current?.MainWindow))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// 判断按钮是否为登录按钮；登录按钮不拦截，避免重复提示。
    /// </summary>
    /// <param name="button">按钮控件。</param>
    /// <returns>登录按钮返回 true。</returns>
    private static bool IsLoginButton(ButtonBase button)
    {
        var text = button.Content as string ?? string.Empty;
        return text.Trim() is "Login" or "Login" or "User Login";
    }

    /// <summary>
    /// 显示登录提示并打开登录窗口。
    /// </summary>
    private static void ShowLoginPrompt()
    {
        if (_loginGuardActive)
        {
            return;
        }

        _loginGuardActive = true;
        try
        {
            MessageBox.Show(
                LocalizationManager.Translate("Please log in before continuing."),
                LocalizationManager.Translate("Login Required"),
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            if (_loginGuardLoginDialogService?.ShowLogin() == true)
            {
                _loginGuardOperationLogService?.Log(
                    "Permission",
                    $"User {_loginGuardAuthService?.CurrentUser?.DisplayName} logged in.");
            }
        }
        finally
        {
            _loginGuardActive = false;
        }
    }

    /// <summary>
    /// 在可视化树中向上查找指定类型的祖先。
    /// </summary>
    /// <typeparam name="T">目标类型。</typeparam>
    /// <param name="element">起始元素。</param>
    /// <returns>找到的祖先；未找到返回 null。</returns>
    private static T? FindAncestor<T>(DependencyObject? element)
        where T : DependencyObject
    {
        while (element is not null)
        {
            if (element is T match)
            {
                return match;
            }

            element = VisualTreeHelper.GetParent(element);
        }

        return null;
    }

    /// <summary>
    /// 创建主窗口并注入其 ViewModel，同时实例化报警服务以订阅设备状态。
    /// </summary>
    /// <returns>应用主窗口。</returns>
    protected override Window CreateShell()
    {
        HookGlobalButtonLoginGuard();
        var shell = Container.Resolve<MainWindow>();
        shell.DataContext = Container.Resolve<MainWindowViewModel>();
        Container.Resolve<IAlarmService>();
        Container.Resolve<HistoryBridge>();
        return shell;
    }

    /// <summary>
    /// 注册应用所需的服务：通信、配方、日志、限位与状态等。
    /// </summary>
    /// <param name="containerRegistry">Prism 容器注册表。</param>
    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        var localizationService = new LocalizationService(
            Path.Combine(AppContext.BaseDirectory, "ui-settings.json"));
        LocalizationManager.Initialize(localizationService);
        ResourceDictionaryManager.Initialize(localizationService);

        var fontSizeService = new FontSizeService(
            Path.Combine(AppContext.BaseDirectory, "font-settings.json"));
        ResourceDictionaryManager.Initialize(fontSizeService);
        containerRegistry.RegisterInstance<IFontSizeService>(fontSizeService);
        containerRegistry.RegisterInstance<ILocalizationService>(localizationService);

        var tagCatalogPath = Path.Combine(AppContext.BaseDirectory, "plctags.json");
        containerRegistry.RegisterInstance<ITagCatalogService>(new JsonTagCatalogService(tagCatalogPath));

        var tagLibraryPath = Path.Combine(AppContext.BaseDirectory, "taglibrary");
        containerRegistry.RegisterInstance<ITagLibraryService>(new JsonTagLibraryService(tagLibraryPath));
        containerRegistry.RegisterSingleton<IPlcService, PlcService>();

        var databasePath = Path.Combine(AppContext.BaseDirectory, "data", "hangrui.db");
        try
        {
            var backupPath = new DatabaseBackupService().BackupOncePerDay(databasePath, "startup");
            if (!string.IsNullOrWhiteSpace(backupPath))
            {
                System.Diagnostics.Debug.WriteLine($"Startup database backup created: {backupPath}");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Database backup failed: {ex.Message}");
        }

        var localDatabase = new LocalDatabase(databasePath);
        containerRegistry.RegisterInstance<ILocalDatabase>(localDatabase);

        try
        {
            new DatabaseMigrationService(localDatabase).Migrate();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Database migration failed: {ex.Message}");
        }

        var authService = new AuthService(
            localDatabase,
            Path.Combine(AppContext.BaseDirectory, "users.json"));
        containerRegistry.RegisterInstance<IAuthService>(authService);
        containerRegistry.RegisterSingleton<ILoginDialogService, LoginDialogService>();
        containerRegistry.RegisterSingleton<IMoldRadiusDialogService, MoldRadiusDialogService>();
        containerRegistry.RegisterInstance<IOperationLogService>(new DatabaseOperationLogService(
            localDatabase,
            authService,
            Path.Combine(AppContext.BaseDirectory, "logs", "operation.log")));
        containerRegistry.RegisterSingleton<ITipsService, HangRuiBendApp.Services.TipsService>();
        containerRegistry.RegisterSingleton<IDeviceStatusService, MockDeviceStatusService>();
        containerRegistry.RegisterInstance<ILimitSettingsService>(
            new JsonLimitSettingsService(Path.Combine(AppContext.BaseDirectory, "limits.json")));
        containerRegistry.RegisterSingleton<IMachineStateService, MachineStateService>();
        containerRegistry.RegisterSingleton<IProductionFlowService, ProductionFlowService>();
        containerRegistry.RegisterSingleton<IAlarmService>(provider => new AlarmService(
            provider.Resolve<IMachineStateService>(),
            Path.Combine(AppContext.BaseDirectory, "logs", "alarms"),
            () => provider.Resolve<IAuthService>().CurrentUser?.DisplayName ?? "System"));
        containerRegistry.RegisterInstance<IRecipeService>(
            new SqlSugarRecipeService(localDatabase, Path.Combine(AppContext.BaseDirectory, "recipes.json")));
        containerRegistry.RegisterSingleton<IBendCompensationService, BendCompensationService>();
        containerRegistry.RegisterSingleton<IBendGeometryStrategy, UShapeBendGeometryStrategy>();
        containerRegistry.RegisterSingleton<ITubePathCalculator, TubePathCalculator>();
        containerRegistry.RegisterSingleton<IMachineService, MockMachineService>();
        containerRegistry.RegisterSingleton<ITubeProgramService, MockTubeProgramService>();
        containerRegistry.RegisterSingleton<IBluetoothDeviceScanner, MockBluetoothDeviceService>();
        containerRegistry.RegisterSingleton<IBluetoothConnector, MockBluetoothDeviceService>();
        containerRegistry.RegisterSingleton<IBluetoothPairingService, MockBluetoothDeviceService>();
        containerRegistry.RegisterInstance<IHistoryService>(
            new JsonHistoryService(Path.Combine(AppContext.BaseDirectory, "logs", "history")));
        containerRegistry.RegisterSingleton<HistoryBridge>();
        containerRegistry.RegisterSingleton<ISimulationService, SimulationService>();
        containerRegistry.RegisterSingleton<IReportService>(provider => new CsvReportService(
            provider.Resolve<IAlarmService>(),
            provider.Resolve<IHistoryService>(),
            Path.Combine(AppContext.BaseDirectory, "reports")));
        containerRegistry.RegisterSingleton<MainWindowViewModel>();
    }

    /// <summary>
    /// 配置模块目录：加载折弯功能模块。
    /// </summary>
    /// <param name="moduleCatalog">Prism 模块目录。</param>
    protected override void ConfigureModuleCatalog(IModuleCatalog moduleCatalog)
    {
        moduleCatalog.AddModule<BendingModule>();
    }

    /// <summary>
    /// UI 线程未处理异常处理：记录崩溃日志并提示用户，避免程序直接退出。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">异常事件参数。</param>
    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        WriteCrashLog(e.Exception);
        MessageBox.Show(
            LocalizationManager.Translate($"Unhandled exception: {e.Exception.Message}"),
            LocalizationManager.Translate("System Error"),
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    /// <summary>
    /// AppDomain 级未处理异常处理：记录崩溃日志。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">异常事件参数。</param>
    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            WriteCrashLog(exception);
        }
    }

    /// <summary>
    /// 把未处理异常追加写入崩溃日志文件。
    /// </summary>
    /// <param name="exception">待记录的异常对象。</param>
    private static void WriteCrashLog(Exception exception)
    {
        try
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "crash.log");
            File.AppendAllText(path,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{exception}{Environment.NewLine}");
        }
        catch (Exception)
        {
            // 忽略日志写入失败。
        }
    }

}
