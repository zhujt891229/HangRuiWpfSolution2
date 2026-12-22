using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;
using HangRuiBendApp.Modules.Bending.Views;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 配方管理 ViewModel：按条件查询配方，并通过弹窗新增、编辑、删除配方。
/// </summary>
public sealed class RecipeManagementViewModel : BindableBase, IDestructible
{
    private readonly IRecipeService _recipeService;
    private readonly IPlcService _plcService;
    private readonly IMachineStateService _machineStateService;
    private readonly IAuthService _authService;
    private readonly IOperationLogService _operationLogService;
    private readonly IBendCompensationService _compensationService;
    private readonly List<BendRecipe> _allRecipes = new();

    private BendRecipe? _selectedRecipe;
    private string _queryText = string.Empty;
    private string _statusMessage = string.Empty;
    private MachineStateSnapshot _snapshot;
    private bool _isConnected;

    /// <summary>
    /// 创建配方管理 ViewModel。
    /// </summary>
    /// <param name="recipeService">配方服务。</param>
    /// <param name="plcService">PLC 通信服务。</param>
    /// <param name="machineStateService">设备状态服务。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    /// <param name="compensationService">推弯补偿计算服务。</param>
    public RecipeManagementViewModel(
        IRecipeService recipeService,
        IPlcService plcService,
        IMachineStateService machineStateService,
        IAuthService authService,
        IOperationLogService operationLogService,
        IBendCompensationService compensationService)
    {
        _recipeService = recipeService;
        _plcService = plcService;
        _machineStateService = machineStateService;
        _authService = authService;
        _operationLogService = operationLogService;
        _compensationService = compensationService;
        _snapshot = machineStateService.Current;
        _isConnected = plcService.IsConnected;

        Recipes = new ObservableCollection<BendRecipe>();
        QueryCommand = new DelegateCommand(ApplyQuery);
        AddCommand = new DelegateCommand(AddRecipe, () => HasManagePermission);
        EditCommand = new DelegateCommand(EditRecipe, CanEditOrDelete);
        DeleteCommand = new DelegateCommand(DeleteRecipe, CanEditOrDelete);
        DownloadCommand = new AsyncDelegateCommand(DownloadAsync, CanDownload);

        _recipeService.Changed += OnRecipesChanged;
        _plcService.ConnectionChanged += OnConnectionChanged;
        _machineStateService.StateChanged += OnMachineStateChanged;
        _authService.AuthChanged += OnAuthChanged;

        Refresh();
        StatusMessage = HasManagePermission
            ? "输入条件查询配方，或点击“新增”创建配方。"
            : "当前账号没有配方编辑权限，仅可查看。";
    }

    /// <summary>当前显示的配方列表。</summary>
    public ObservableCollection<BendRecipe> Recipes { get; }

    /// <summary>当前选中的配方。</summary>
    public BendRecipe? SelectedRecipe
    {
        get => _selectedRecipe;
        set
        {
            if (SetProperty(ref _selectedRecipe, value))
            {
                RaiseCommands();
            }
        }
    }

    /// <summary>查询条件。</summary>
    public string QueryText
    {
        get => _queryText;
        set => SetProperty(ref _queryText, value);
    }

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>当前是否已连接 PLC。</summary>
    public bool IsConnected
    {
        get => _isConnected;
        private set => SetProperty(ref _isConnected, value);
    }

    /// <summary>当前设备状态快照。</summary>
    public MachineStateSnapshot Snapshot
    {
        get => _snapshot;
        private set => SetProperty(ref _snapshot, value);
    }

    /// <summary>下载提示文字。</summary>
    public string DownloadHint => CanDownload()
        ? $"允许下载：当前配方 {SelectedRecipe?.Name ?? "--"}，目标角度 180.0°"
        : IsConnected
            ? "当前设备状态不满足下载条件，请停止循环并确认无故障。"
            : "请先连接 PLC，并确保设备无故障、未在自动循环中。";

    /// <summary>当前账号是否有配方管理权限。</summary>
    public bool HasManagePermission => _authService.HasPermission(Permission.EditRecipe);

    /// <summary>查询配方命令。</summary>
    public DelegateCommand QueryCommand { get; }

    /// <summary>新增配方命令。</summary>
    public DelegateCommand AddCommand { get; }

    /// <summary>编辑配方命令。</summary>
    public DelegateCommand EditCommand { get; }

    /// <summary>删除配方命令。</summary>
    public DelegateCommand DeleteCommand { get; }

    /// <summary>下载目标角度命令。</summary>
    public AsyncDelegateCommand DownloadCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _recipeService.Changed -= OnRecipesChanged;
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _machineStateService.StateChanged -= OnMachineStateChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    /// <summary>按查询条件过滤配方。</summary>
    private void ApplyQuery()
    {
        var keyword = QueryText.Trim();
        Recipes.Clear();

        var matched = _allRecipes.Where(item =>
            string.IsNullOrWhiteSpace(keyword)
            || item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.Material.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.BendMode.Contains(keyword, StringComparison.OrdinalIgnoreCase));

        foreach (var recipe in matched)
        {
            Recipes.Add(recipe);
        }

        SelectedRecipe = null;
        StatusMessage = string.IsNullOrWhiteSpace(keyword)
            ? $"共 {Recipes.Count} 个配方。"
            : $"查询到 {Recipes.Count} 个匹配配方。";
    }

    /// <summary>新增配方。</summary>
    private void AddRecipe()
    {
        var viewModel = new RecipeEditViewModel(null, true, _compensationService);
        if (!ShowEditor(viewModel))
        {
            return;
        }

        var recipe = viewModel.ToRecipe();
        _recipeService.AddOrUpdate(recipe);
        Refresh();
        SelectedRecipe = Recipes.FirstOrDefault(item => item.Id == recipe.Id);
        StatusMessage = $"配方“{recipe.Name}”已新增并写入数据库。";
        _operationLogService.Log("配方", StatusMessage);
    }

    /// <summary>编辑当前选中配方。</summary>
    private void EditRecipe()
    {
        if (SelectedRecipe is null)
        {
            return;
        }

        var viewModel = new RecipeEditViewModel(SelectedRecipe, false, _compensationService);
        if (!ShowEditor(viewModel))
        {
            return;
        }

        var recipe = viewModel.ToRecipe();
        _recipeService.AddOrUpdate(recipe);
        Refresh();
        SelectedRecipe = Recipes.FirstOrDefault(item => item.Id == recipe.Id);
        StatusMessage = $"配方“{recipe.Name}”已修改并写入数据库。";
        _operationLogService.Log("配方", StatusMessage);
    }

    /// <summary>删除当前选中配方。</summary>
    private void DeleteRecipe()
    {
        if (SelectedRecipe is null)
        {
            return;
        }

        var name = SelectedRecipe.Name;
        var confirm = LocalizationManager.Translate($"确认删除配方“{name}”？该操作不可恢复。");
        if (MessageBox.Show(
                confirm,
                LocalizationManager.Translate("配方管理"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        _recipeService.Delete(SelectedRecipe.Id);
        Refresh();
        StatusMessage = $"配方“{name}”已删除。";
        _operationLogService.Log("配方", StatusMessage);
    }

    /// <summary>显示配方编辑弹窗。</summary>
    /// <param name="viewModel">弹窗 ViewModel。</param>
    /// <returns>点击保存返回 true。</returns>
    private static bool ShowEditor(RecipeEditViewModel viewModel)
    {
        var window = new RecipeEditWindow
        {
            Owner = Application.Current.MainWindow,
            DataContext = viewModel
        };
        return window.ShowDialog() == true;
    }

    /// <summary>是否允许编辑或删除配方。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanEditOrDelete() => HasManagePermission && SelectedRecipe is not null;

    /// <summary>
    /// 是否允许向 PLC 下发目标角度。
    /// </summary>
    /// <returns>允许返回 true。</returns>
    private bool CanDownload()
    {
        return _authService.HasPermission(Permission.DownloadRecipe)
               && _authService.HasPermission(Permission.WriteCriticalParameter)
               && IsConnected
               && !Snapshot.FaultActive
               && !Snapshot.EmergencyStop
               && !Snapshot.CycleEnabled
               && SelectedRecipe is not null;
    }

    /// <summary>
    /// 把选中配方的默认工步角度写入 PLC。
    /// </summary>
    private async Task DownloadAsync()
    {
        try
        {
            if (SelectedRecipe is null)
            {
                return;
            }

            var tag = _plcService.Tags.FirstOrDefault(item => item.Name == "目标弯曲角度");
            if (tag is null)
            {
                throw new InvalidOperationException("点位表中缺少“目标弯曲角度”，请检查 plctags.json。");
            }

            if (tag.Access is not (TagAccess.Write or TagAccess.ReadWrite))
            {
                throw new InvalidOperationException("“目标弯曲角度”点位未配置为可写。");
            }

            var step = SelectedRecipe.Steps.FirstOrDefault();
            var angle = step?.BendAngle ?? 180;
            await _plcService.WriteAsync(tag, angle);
            StatusMessage = $"配方“{SelectedRecipe.Name}”目标角度 {angle}° 已下载到 PLC。";
            _operationLogService.Log("配方", StatusMessage);
        }
        catch (Exception ex)
        {
            StatusMessage = $"下载失败：{ex.Message}";
            _operationLogService.Log("配方", StatusMessage, "错误");
        }
    }

    /// <summary>刷新配方列表。</summary>
    private void Refresh()
    {
        var selectedId = SelectedRecipe?.Id;
        _allRecipes.Clear();
        _allRecipes.AddRange(_recipeService.Recipes);
        ApplyQuery();
        SelectedRecipe = _allRecipes.FirstOrDefault(item =>
            string.Equals(item.Id, selectedId, StringComparison.OrdinalIgnoreCase));
        RaisePropertyChanged(nameof(HasManagePermission));
        RaiseCommands();
    }

    /// <summary>刷新命令可用状态。</summary>
    private void RaiseCommands()
    {
        AddCommand.RaiseCanExecuteChanged();
        EditCommand.RaiseCanExecuteChanged();
        DeleteCommand.RaiseCanExecuteChanged();
        DownloadCommand.RaiseCanExecuteChanged();
        RaisePropertyChanged(nameof(DownloadHint));
    }

    /// <summary>配方集合变化回调。</summary>
    private void OnRecipesChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(Refresh);
    }

    /// <summary>PLC 连接状态变化回调。</summary>
    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = e.IsConnected;
            StatusMessage = e.Message;
            RaiseCommands();
        });
    }

    /// <summary>设备状态变化回调。</summary>
    private void OnMachineStateChanged(object? sender, MachineStateSnapshot snapshot)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Snapshot = snapshot;
            RaiseCommands();
        });
    }

    /// <summary>登录状态变化回调。</summary>
    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            RaisePropertyChanged(nameof(HasManagePermission));
            RaiseCommands();
        });
    }
}
