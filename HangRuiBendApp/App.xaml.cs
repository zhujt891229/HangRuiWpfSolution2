using System.IO;
using System.Windows;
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
    /// <summary>
    /// 启动入口：注册全局未处理异常处理，再执行基类启动流程。
    /// </summary>
    /// <param name="e">启动参数。</param>
    protected override void OnStartup(StartupEventArgs e)
    {
        Dispatcher.UnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        base.OnStartup(e);
    }

    /// <summary>
    /// 创建主窗口并注入其 ViewModel，同时实例化报警服务以订阅设备状态。
    /// </summary>
    /// <returns>应用主窗口。</returns>
    protected override Window CreateShell()
    {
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
        containerRegistry.RegisterInstance<ILocalizationService>(localizationService);

        var tagCatalogPath = Path.Combine(AppContext.BaseDirectory, "plctags.json");
        containerRegistry.RegisterInstance<ITagCatalogService>(new JsonTagCatalogService(tagCatalogPath));

        var tagLibraryPath = Path.Combine(AppContext.BaseDirectory, "taglibrary");
        containerRegistry.RegisterInstance<ITagLibraryService>(new JsonTagLibraryService(tagLibraryPath));
        containerRegistry.RegisterSingleton<IPlcService, PlcService>();

        var localDatabase = new LocalDatabase(
            Path.Combine(AppContext.BaseDirectory, "data", "hangrui.db"));
        containerRegistry.RegisterInstance<ILocalDatabase>(localDatabase);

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
        containerRegistry.RegisterSingleton<IDeviceStatusService, MockDeviceStatusService>();
        containerRegistry.RegisterInstance<ILimitSettingsService>(
            new JsonLimitSettingsService(Path.Combine(AppContext.BaseDirectory, "limits.json")));
        containerRegistry.RegisterSingleton<IMachineStateService, MachineStateService>();
        containerRegistry.RegisterSingleton<IProductionFlowService, ProductionFlowService>();
        containerRegistry.RegisterSingleton<IAlarmService>(provider => new AlarmService(
            provider.Resolve<IMachineStateService>(),
            Path.Combine(AppContext.BaseDirectory, "logs", "alarms"),
            () => provider.Resolve<IAuthService>().CurrentUser?.DisplayName ?? "系统"));
        containerRegistry.RegisterInstance<IRecipeService>(
            new SqlSugarRecipeService(localDatabase, Path.Combine(AppContext.BaseDirectory, "recipes.json")));
        containerRegistry.RegisterSingleton<IBendCompensationService, BendCompensationService>();
        containerRegistry.RegisterSingleton<ITubePathCalculator, TubePathCalculator>();
        containerRegistry.RegisterSingleton<IMachineService, MockMachineService>();
        containerRegistry.RegisterSingleton<ITubeProgramService, MockTubeProgramService>();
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
            LocalizationManager.Translate($"发生未处理异常：{e.Exception.Message}"),
            LocalizationManager.Translate("系统错误"),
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
