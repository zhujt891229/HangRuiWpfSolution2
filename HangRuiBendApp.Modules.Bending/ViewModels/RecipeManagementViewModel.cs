using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 配方管理 ViewModel：负责配方的浏览、编辑、工步增删排序与向 PLC 下发目标角度。
/// 编辑时始终操作配方的副本，避免直接改动已保存的配方。
/// </summary>
public sealed class RecipeManagementViewModel : BindableBase, IDestructible
{
    /// <summary>配方服务，用于读取与保存配方。</summary>
    private readonly IRecipeService _recipeService;

    /// <summary>PLC 通信服务，用于下发目标角度。</summary>
    private readonly IPlcService _plcService;

    /// <summary>设备状态服务，用于判断是否允许下发。</summary>
    private readonly IMachineStateService _machineStateService;

    /// <summary>认证服务，用于校验编辑与下发权限。</summary>
    private readonly IAuthService _authService;

    /// <summary>操作日志服务，用于记录配方操作历史。</summary>
    private readonly IOperationLogService _operationLogService;

    /// <summary>推弯补偿计算服务。</summary>
    private readonly IBendCompensationService _compensationService;

    /// <summary>会触发推弯补偿结果失效的配方属性名集合。</summary>
    private static readonly HashSet<string> CompensationInputPropertyNames = new(StringComparer.Ordinal)
    {
        nameof(BendRecipe.BendMode),
        nameof(BendRecipe.CompensationD1),
        nameof(BendRecipe.CompensationD2),
        nameof(BendRecipe.CompensationMeasurementSpan),
        nameof(BendRecipe.CompensationBendRadius),
        nameof(BendRecipe.TubeDiameter),
        nameof(BendRecipe.WallThickness),
        nameof(BendRecipe.Material)
    };

    /// <summary>本页面创建的全部命令，便于统一刷新可用状态。</summary>
    private readonly List<DelegateCommandBase> _commands = new();

    /// <summary>是否正在由程序写入补偿结果，用于抑制输入变更导致的结果重置。</summary>
    private bool _suppressCompensationReset;

    /// <summary>推弯补偿计算状态文字。</summary>
    private string _compensationStateText = "未计算";

    /// <summary>正在编辑的配方副本。</summary>
    private BendRecipe? _editing;

    /// <summary>当前选中的已保存配方。</summary>
    private BendRecipe? _selectedRecipe;

    /// <summary>当前选中的工步。</summary>
    private BendProcessStep? _selectedStep;

    /// <summary>当前设备状态快照。</summary>
    private MachineStateSnapshot _snapshot;

    /// <summary>当前是否已连接 PLC。</summary>
    private bool _isConnected;

    /// <summary>状态提示文字。</summary>
    private string _statusMessage;

    /// <summary>
    /// 创建 ViewModel、加载配方列表并注册命令。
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
        _statusMessage = _isConnected
            ? "已连接 PLC，可选择配方并下载目标角度。"
            : "未连接 PLC，可编辑并保存配方；连接后可下载目标角度。";

        Recipes = new ObservableCollection<BendRecipe>(_recipeService.Recipes);
        _selectedRecipe = Recipes.FirstOrDefault();
        CopyToEditing(_selectedRecipe);

        NewCommand = Register(new DelegateCommand(NewRecipe));
        DeleteCommand = Register(new DelegateCommand(DeleteRecipe, () => _selectedRecipe is not null));
        SaveLocalCommand = Register(new DelegateCommand(SaveLocal, CanSaveLocal));
        AddStepCommand = Register(new DelegateCommand(AddStep));
        RemoveStepCommand = Register(new DelegateCommand(RemoveStep, () => SelectedStep is not null));
        MoveStepUpCommand = Register(new DelegateCommand(() => MoveStep(-1), CanMoveStepUp));
        MoveStepDownCommand = Register(new DelegateCommand(() => MoveStep(1), CanMoveStepDown));
        CalculateCompensationCommand = Register(new DelegateCommand(CalculateCompensation, CanCalculateCompensation));
        DownloadCommand = Register(new AsyncDelegateCommand(DownloadAsync, CanDownload));

        _recipeService.Changed += OnRecipesChanged;
        _plcService.ConnectionChanged += OnConnectionChanged;
        _machineStateService.StateChanged += OnMachineStateChanged;
        _authService.AuthChanged += OnAuthChanged;
    }

    /// <summary>已保存的配方集合。</summary>
    public ObservableCollection<BendRecipe> Recipes { get; }

    /// <summary>正在编辑的工步集合。</summary>
    public ObservableCollection<BendProcessStep> Steps { get; } = new();

    /// <summary>可选弯曲模式。</summary>
    public IReadOnlyList<string> BendModes { get; } = new[] { "推弯", "拉弯（模弯）" };

    /// <summary>推弯补偿计算状态文字。</summary>
    public string CompensationStateText
    {
        get => _compensationStateText;
        private set => SetProperty(ref _compensationStateText, value);
    }

    /// <summary>正在编辑的配方副本。</summary>
    public BendRecipe? Editing
    {
        get => _editing;
        private set => SetProperty(ref _editing, value);
    }

    /// <summary>当前选中的已保存配方，切换时同步刷新编辑区。</summary>
    public BendRecipe? SelectedRecipe
    {
        get => _selectedRecipe;
        set
        {
            if (SetProperty(ref _selectedRecipe, value))
            {
                CopyToEditing(value);
            }
        }
    }

    /// <summary>当前选中的工步。</summary>
    public BendProcessStep? SelectedStep
    {
        get => _selectedStep;
        set => SetProperty(ref _selectedStep, value);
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

    /// <summary>状态提示文字。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>下载提示文字：说明当前是否允许下载以及将要下发的角度。</summary>
    public string DownloadHint => CanDownload()
        ? $"允许下载：当前工步 {SelectedStep?.StepNo.ToString() ?? "--"}，目标角度 {SelectedStep?.BendAngle.ToString("F1") ?? "--"}°"
        : IsConnected
            ? "当前设备状态不满足下载条件，请停止循环并确认无故障。"
            : "请先连接 PLC，并确保设备无故障、未在自动循环中。";

    /// <summary>新建配方的命令。</summary>
    public DelegateCommand NewCommand { get; }

    /// <summary>删除配方的命令。</summary>
    public DelegateCommand DeleteCommand { get; }

    /// <summary>保存配方到本地的命令。</summary>
    public DelegateCommand SaveLocalCommand { get; }

    /// <summary>添加工步的命令。</summary>
    public DelegateCommand AddStepCommand { get; }

    /// <summary>删除工步的命令。</summary>
    public DelegateCommand RemoveStepCommand { get; }

    /// <summary>上移工步的命令。</summary>
    public DelegateCommand MoveStepUpCommand { get; }

    /// <summary>下移工步的命令。</summary>
    public DelegateCommand MoveStepDownCommand { get; }

    /// <summary>计算推弯补偿的命令。</summary>
    public DelegateCommand CalculateCompensationCommand { get; }

    /// <summary>向 PLC 下发目标角度的命令。</summary>
    public AsyncDelegateCommand DownloadCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        if (_editing is not null)
        {
            _editing.PropertyChanged -= OnEditingPropertyChanged;
        }

        _recipeService.Changed -= OnRecipesChanged;
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _machineStateService.StateChanged -= OnMachineStateChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    /// <summary>
    /// 登记命令，便于统一刷新可用状态。
    /// </summary>
    /// <typeparam name="T">命令类型。</typeparam>
    /// <param name="command">待登记的命令。</param>
    /// <returns>登记后的命令。</returns>
    private T Register<T>(T command) where T : DelegateCommandBase
    {
        _commands.Add(command);
        return command;
    }

    /// <summary>
    /// 把配方复制到编辑区（深拷贝），并刷新工步列表。
    /// </summary>
    /// <param name="source">源配方，可为空（此时创建空白配方）。</param>
    private void CopyToEditing(BendRecipe? source)
    {
        if (_editing is not null)
        {
            _editing.PropertyChanged -= OnEditingPropertyChanged;
        }

        var next = source?.Clone() ?? new BendRecipe { Name = "新配方" };
        next.PropertyChanged += OnEditingPropertyChanged;
        Editing = next;
        Steps.Clear();
        foreach (var step in next.Steps)
        {
            Steps.Add(step);
        }

        SelectedStep = Steps.FirstOrDefault();
        CompensationStateText = next.IsCompensationCalculated ? "已计算" : "未计算";
        RaiseCommands();
    }

    /// <summary>是否允许计算推弯补偿。</summary>
    /// <returns>当前存在编辑中的配方时返回 true。</returns>
    private bool CanCalculateCompensation() => Editing is not null;

    /// <summary>
    /// 根据实测 D1、D2、测量间距 L 与弯曲半径 R 计算推弯补偿，并写回配方与当前选中工步。
    /// </summary>
    private void CalculateCompensation()
    {
        if (Editing is null)
        {
            return;
        }

        if (!string.Equals(Editing.BendMode, "推弯", StringComparison.Ordinal))
        {
            StatusMessage = "仅推弯模式需要计算推弯补偿，请先将弯曲模式切换为推弯。";
            _operationLogService.Log("配方", StatusMessage, "警告");
            return;
        }

        var result = _compensationService.Calculate(new BendCompensationRequest
        {
            D1 = Editing.CompensationD1,
            D2 = Editing.CompensationD2,
            MeasurementSpan = Editing.CompensationMeasurementSpan,
            BendRadius = Editing.CompensationBendRadius
        });

        if (!result.IsSuccess)
        {
            StatusMessage = $"补偿计算失败：{result.ErrorMessage}";
            _operationLogService.Log("配方", StatusMessage, "警告");
            return;
        }

        _suppressCompensationReset = true;
        Editing.CompensationAngleDegrees = result.AngleCompensationDegrees;
        Editing.PushStrokeCompensation = result.ExtraPushLength;
        Editing.CompensationCalculatedAt = DateTime.Now;
        Editing.IsCompensationCalculated = true;
        if (SelectedStep is not null)
        {
            SelectedStep.Compensation = result.ExtraPushLength;
        }

        _suppressCompensationReset = false;
        CompensationStateText = "已计算";
        StatusMessage = SelectedStep is not null
            ? $"推弯补偿已计算：角度补偿 {result.AngleCompensationDegrees:F4}°，额外推折长度 {result.ExtraPushLength:F3} mm，已写入工步 {SelectedStep.StepNo}。"
            : $"推弯补偿已计算：角度补偿 {result.AngleCompensationDegrees:F4}°，额外推折长度 {result.ExtraPushLength:F3} mm。";
        _operationLogService.Log("配方", StatusMessage);
        RaiseCommands();
    }

    /// <summary>
    /// 配方输入发生变化时使已计算的推弯补偿失效，避免保存过期补偿值。
    /// </summary>
    /// <param name="sender">发生变更的配方。</param>
    /// <param name="e">属性变更参数。</param>
    private void OnEditingPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_suppressCompensationReset
            || Editing is null
            || string.IsNullOrEmpty(e.PropertyName)
            || !CompensationInputPropertyNames.Contains(e.PropertyName))
        {
            return;
        }

        if (!Editing.IsCompensationCalculated
            && Editing.CompensationAngleDegrees == 0
            && Editing.PushStrokeCompensation == 0
            && Editing.CompensationCalculatedAt is null)
        {
            return;
        }

        _suppressCompensationReset = true;
        Editing.IsCompensationCalculated = false;
        Editing.CompensationAngleDegrees = 0;
        Editing.PushStrokeCompensation = 0;
        Editing.CompensationCalculatedAt = null;
        _suppressCompensationReset = false;
        CompensationStateText = "未计算";
        StatusMessage = "补偿输入参数已变更，请重新计算推弯补偿。";
    }

    /// <summary>是否允许保存配方到本地。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanSaveLocal() =>
        _authService.HasPermission(Permission.EditRecipe)
        && Editing is not null
        && !string.IsNullOrWhiteSpace(Editing.Name);

    /// <summary>是否允许上移当前工步。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanMoveStepUp() => SelectedStep is not null && Steps.IndexOf(SelectedStep) > 0;

    /// <summary>是否允许下移当前工步。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanMoveStepDown() => SelectedStep is not null && Steps.IndexOf(SelectedStep) < Steps.Count - 1;

    /// <summary>
    /// 是否允许向 PLC 下发目标角度：需具备权限、已连接、无故障、急停未按下、未在自动循环中。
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
               && Steps.Count > 0
               && SelectedStep is not null;
    }

    /// <summary>新建一个空白配方。</summary>
    private void NewRecipe()
    {
        _selectedRecipe = null;
        RaisePropertyChanged(nameof(SelectedRecipe));
        CopyToEditing(new BendRecipe { Name = "新配方" });
        StatusMessage = "已新建空白配方，请填写参数、计算推弯补偿后点击“保存到本地”。";
    }

    /// <summary>删除当前选中的配方。</summary>
    private void DeleteRecipe()
    {
        if (_selectedRecipe is null)
        {
            return;
        }

        var name = _selectedRecipe.Name;
        _recipeService.Delete(_selectedRecipe.Id);
        var next = Recipes.FirstOrDefault();
        _selectedRecipe = next;
        RaisePropertyChanged(nameof(SelectedRecipe));
        CopyToEditing(next);
        StatusMessage = $"配方“{name}”已删除。";
    }

    /// <summary>把编辑区的配方与工步保存到本地。</summary>
    private void SaveLocal()
    {
        if (Editing is null)
        {
            return;
        }

        if (string.Equals(Editing.BendMode, "推弯", StringComparison.Ordinal)
            && !Editing.IsCompensationCalculated)
        {
            StatusMessage = "推弯模式下请先输入 D1、D2、L、R 并点击“计算补偿”，再保存配方。";
            _operationLogService.Log("配方", StatusMessage, "警告");
            return;
        }

        for (var index = 0; index < Steps.Count; index++)
        {
            Steps[index].StepNo = index + 1;
        }

        Editing.Steps = Steps.ToList();
        _recipeService.AddOrUpdate(Editing);

        var saved = Recipes.FirstOrDefault(item => item.Id == Editing.Id);
        _selectedRecipe = saved;
        RaisePropertyChanged(nameof(SelectedRecipe));
        CopyToEditing(saved);
        StatusMessage = $"配方“{Editing.Name}”已保存到本地（共 {Steps.Count} 道工序）。";
        _operationLogService.Log("配方", StatusMessage);
    }

    /// <summary>在末尾添加工步。</summary>
    private void AddStep()
    {
        var step = new BendProcessStep
        {
            StepNo = Steps.Count + 1,
            ToolRadius = 6
        };
        Steps.Add(step);
        SelectedStep = step;
        RaiseCommands();
        StatusMessage = $"已添加工步 {step.StepNo}，请填写工序参数。";
    }

    /// <summary>删除当前选中的工步并重新编号。</summary>
    private void RemoveStep()
    {
        if (SelectedStep is null)
        {
            return;
        }

        var index = Steps.IndexOf(SelectedStep);
        Steps.RemoveAt(index);
        SelectedStep = Steps.Count > 0 ? Steps[Math.Min(index, Steps.Count - 1)] : null;
        RenumberSteps();
        RaiseCommands();
        StatusMessage = "已删除选中工步，工序编号已重新排列。";
    }

    /// <summary>
    /// 上下移动当前工步。
    /// </summary>
    /// <param name="offset">移动偏移量，-1 表示上移，1 表示下移。</param>
    private void MoveStep(int offset)
    {
        if (SelectedStep is null)
        {
            return;
        }

        var index = Steps.IndexOf(SelectedStep);
        var target = index + offset;
        if (target < 0 || target >= Steps.Count)
        {
            return;
        }

        Steps.RemoveAt(index);
        Steps.Insert(target, SelectedStep);
        RenumberSteps();
        RaiseCommands();
    }

    /// <summary>按顺序重新编号工步。</summary>
    private void RenumberSteps()
    {
        for (var index = 0; index < Steps.Count; index++)
        {
            Steps[index].StepNo = index + 1;
        }
    }

    /// <summary>把选中工步的折弯角度写入 PLC 的“目标弯曲角度”点位。</summary>
    private async Task DownloadAsync()
    {
        try
        {
            if (Editing is null || SelectedStep is null)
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

            await _plcService.WriteAsync(tag, SelectedStep.BendAngle);
            StatusMessage = $"工步 {SelectedStep.StepNo} 目标角度 {SelectedStep.BendAngle:F1}° 已下载到 PLC。";
            _operationLogService.Log("配方", $"{Editing.Name}：{StatusMessage}");
        }
        catch (Exception ex)
        {
            StatusMessage = $"下载失败：{ex.Message}";
            _operationLogService.Log("配方", StatusMessage, "错误");
        }
    }

    /// <summary>
    /// 配方集合变化回调：刷新列表并保持选中项。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">事件参数。</param>
    private void OnRecipesChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            var selectedId = _selectedRecipe?.Id;
            Recipes.Clear();
            foreach (var recipe in _recipeService.Recipes)
            {
                Recipes.Add(recipe);
            }

            var next = Recipes.FirstOrDefault(item => item.Id == selectedId) ?? Recipes.FirstOrDefault();
            if (!ReferenceEquals(_selectedRecipe, next))
            {
                _selectedRecipe = next;
                RaisePropertyChanged(nameof(SelectedRecipe));
            }

            RaiseCommands();
        });
    }

    /// <summary>
    /// 连接状态变化回调：刷新连接标记与提示文字。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">连接状态事件参数。</param>
    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = e.IsConnected;
            StatusMessage = e.Message;
            RaiseCommands();
        });
    }

    /// <summary>
    /// 设备状态变化回调：刷新快照与下载提示。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="snapshot">新的设备状态快照。</param>
    private void OnMachineStateChanged(object? sender, MachineStateSnapshot snapshot)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Snapshot = snapshot;
            RaisePropertyChanged(nameof(DownloadHint));
            RaiseCommands();
        });
    }

    /// <summary>
    /// 登录状态变化回调：按最新权限刷新命令可用状态。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">事件参数。</param>
    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(RaiseCommands);
    }

    /// <summary>刷新全部命令的可用状态与下载提示。</summary>
    private void RaiseCommands()
    {
        foreach (var command in _commands)
        {
            command.RaiseCanExecuteChanged();
        }

        RaisePropertyChanged(nameof(DownloadHint));
    }
}
