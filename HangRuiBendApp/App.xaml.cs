using System.IO;
using System.Windows;
using System.Windows.Threading;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Modules.Bending;
using HangRuiBendApp.Services;
using HangRuiBendApp.ViewModels;
using Prism.DryIoc;
using Prism.Ioc;
using Prism.Modularity;

namespace HangRuiBendApp;

public partial class App : PrismApplication
{
    protected override void OnStartup(StartupEventArgs e)
    {
        Dispatcher.UnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        base.OnStartup(e);
    }

    protected override Window CreateShell()
    {
        var shell = Container.Resolve<MainWindow>();
        shell.DataContext = Container.Resolve<MainWindowViewModel>();
        Container.Resolve<IAlarmService>();
        return shell;
    }

    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        var tagCatalogPath = Path.Combine(AppContext.BaseDirectory, "plctags.json");
        containerRegistry.RegisterInstance<ITagCatalogService>(new JsonTagCatalogService(tagCatalogPath));
        containerRegistry.RegisterSingleton<IPlcService, PlcService>();

        var authService = new AuthService();
        containerRegistry.RegisterInstance<IAuthService>(authService);
        containerRegistry.RegisterSingleton<ILoginDialogService, LoginDialogService>();
        containerRegistry.RegisterInstance<IOperationLogService>(new FileOperationLogService(
            Path.Combine(AppContext.BaseDirectory, "logs", "operation.log"),
            authService));
        containerRegistry.RegisterSingleton<IDeviceStatusService, MockDeviceStatusService>();
        containerRegistry.RegisterInstance<ILimitSettingsService>(
            new JsonLimitSettingsService(Path.Combine(AppContext.BaseDirectory, "limits.json")));
        containerRegistry.RegisterSingleton<IMachineStateService, MachineStateService>();
        containerRegistry.RegisterSingleton<IAlarmService, AlarmService>();
        containerRegistry.RegisterInstance<IRecipeService>(
            new JsonRecipeService(Path.Combine(AppContext.BaseDirectory, "recipes.json")));
        containerRegistry.RegisterSingleton<ITubePathCalculator, TubePathCalculator>();
        containerRegistry.RegisterSingleton<IMachineService, MockMachineService>();
        containerRegistry.RegisterSingleton<ITubeProgramService, MockTubeProgramService>();
        containerRegistry.RegisterSingleton<MainWindowViewModel>();
    }

    protected override void ConfigureModuleCatalog(IModuleCatalog moduleCatalog)
    {
        moduleCatalog.AddModule<BendingModule>();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        WriteCrashLog(e.Exception);
        MessageBox.Show($"发生未处理异常：{e.Exception.Message}", "系统错误", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
        {
            WriteCrashLog(exception);
        }
    }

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
