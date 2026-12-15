using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

public sealed class RecipeManagementViewModel : BindableBase, IDestructible
{
    private readonly IRecipeService _recipeService;
    private readonly IPlcService _plcService;
    private readonly IMachineStateService _machineStateService;
    private readonly IAuthService _authService;
    private readonly IOperationLogService _operationLogService;
    private readonly List<DelegateCommandBase> _commands = new();

    private BendRecipe? _editing;
    private BendRecipe? _selectedRecipe;
    private BendProcessStep? _selectedStep;
    private MachineStateSnapshot _snapshot;
    private bool _isConnected;
    private string _statusMessage;

    public RecipeManagementViewModel(
        IRecipeService recipeService,
        IPlcService plcService,
        IMachineStateService machineStateService,
        IAuthService authService,
        IOperationLogService operationLogService)
    {
        _recipeService = recipeService;
        _plcService = plcService;
        _machineStateService = machineStateService;
        _authService = authService;
        _operationLogService = operationLogService;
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
        DownloadCommand = Register(new AsyncDelegateCommand(DownloadAsync, CanDownload));

        _recipeService.Changed += OnRecipesChanged;
        _plcService.ConnectionChanged += OnConnectionChanged;
        _machineStateService.StateChanged += OnMachineStateChanged;
        _authService.AuthChanged += OnAuthChanged;
    }

    public ObservableCollection<BendRecipe> Recipes { get; }

    public ObservableCollection<BendProcessStep> Steps { get; } = new();

    public BendRecipe? Editing
    {
        get => _editing;
        private set => SetProperty(ref _editing, value);
    }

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

    public BendProcessStep? SelectedStep
    {
        get => _selectedStep;
        set => SetProperty(ref _selectedStep, value);
    }

    public bool IsConnected
    {
        get => _isConnected;
        private set => SetProperty(ref _isConnected, value);
    }

    public MachineStateSnapshot Snapshot
    {
        get => _snapshot;
        private set => SetProperty(ref _snapshot, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string DownloadHint => CanDownload()
        ? $"允许下载：当前工步 {SelectedStep?.StepNo.ToString() ?? "--"}，目标角度 {SelectedStep?.BendAngle.ToString("F1") ?? "--"}°"
        : IsConnected
            ? "当前设备状态不满足下载条件，请停止循环并确认无故障。"
            : "请先连接 PLC，并确保设备无故障、未在自动循环中。";

    public DelegateCommand NewCommand { get; }

    public DelegateCommand DeleteCommand { get; }

    public DelegateCommand SaveLocalCommand { get; }

    public DelegateCommand AddStepCommand { get; }

    public DelegateCommand RemoveStepCommand { get; }

    public DelegateCommand MoveStepUpCommand { get; }

    public DelegateCommand MoveStepDownCommand { get; }

    public AsyncDelegateCommand DownloadCommand { get; }

    public void Destroy()
    {
        _recipeService.Changed -= OnRecipesChanged;
        _plcService.ConnectionChanged -= OnConnectionChanged;
        _machineStateService.StateChanged -= OnMachineStateChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    private T Register<T>(T command) where T : DelegateCommandBase
    {
        _commands.Add(command);
        return command;
    }

    private void CopyToEditing(BendRecipe? source)
    {
        var next = source?.Clone() ?? new BendRecipe { Name = "新配方" };
        Editing = next;
        Steps.Clear();
        foreach (var step in next.Steps)
        {
            Steps.Add(step);
        }

        SelectedStep = Steps.FirstOrDefault();
        RaiseCommands();
    }

    private bool CanSaveLocal() =>
        _authService.HasPermission(Permission.EditRecipe)
        && Editing is not null
        && !string.IsNullOrWhiteSpace(Editing.Name);

    private bool CanMoveStepUp() => SelectedStep is not null && Steps.IndexOf(SelectedStep) > 0;

    private bool CanMoveStepDown() => SelectedStep is not null && Steps.IndexOf(SelectedStep) < Steps.Count - 1;

    private bool CanDownload()
    {
        return _authService.HasPermission(Permission.DownloadRecipe)
               && IsConnected
               && !Snapshot.FaultActive
               && !Snapshot.EmergencyStop
               && !Snapshot.CycleEnabled
               && Steps.Count > 0
               && SelectedStep is not null;
    }

    private void NewRecipe()
    {
        _selectedRecipe = null;
        RaisePropertyChanged(nameof(SelectedRecipe));
        CopyToEditing(new BendRecipe { Name = "新配方" });
        StatusMessage = "已新建空白配方，填写参数后点击“保存到本地”。";
    }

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

    private void SaveLocal()
    {
        if (Editing is null)
        {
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

    private void RenumberSteps()
    {
        for (var index = 0; index < Steps.Count; index++)
        {
            Steps[index].StepNo = index + 1;
        }
    }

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

    private void OnConnectionChanged(object? sender, PlcConnectionStateChangedEventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            IsConnected = e.IsConnected;
            StatusMessage = e.Message;
            RaiseCommands();
        });
    }

    private void OnMachineStateChanged(object? sender, MachineStateSnapshot snapshot)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Snapshot = snapshot;
            RaisePropertyChanged(nameof(DownloadHint));
            RaiseCommands();
        });
    }

    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(RaiseCommands);
    }

    private void RaiseCommands()
    {
        foreach (var command in _commands)
        {
            command.RaiseCanExecuteChanged();
        }

        RaisePropertyChanged(nameof(DownloadHint));
    }
}
