using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation;

namespace HangRuiBendApp.Visualization.ViewModels;

/// <summary>
/// 折弯 3D 演示 ViewModel：驱动“送料 → 抵料 → 折弯 → 模具回退”的成形流程，
/// 并把路径解算结果与各机构位姿提供给 3D 视图绑定。
/// </summary>
public sealed class BendSimulationViewModel : BindableBase, IDestructible
{
    /// <summary>送料阶段结束进度（0~1）。</summary>
    private const double FeedEndProgress = 0.25;

    /// <summary>推弯模具抵住管料的阶段结束进度。</summary>
    private const double ApproachEndProgress = 0.33;

    /// <summary>折弯到目标角度的阶段结束进度。</summary>
    private const double BendEndProgress = 0.83;

    /// <summary>送料阶段管料沿 X 方向移动的距离（mm）。</summary>
    private const double FeedDistance = 500;

    /// <summary>推弯模具的半径（mm）。</summary>
    private const double PushDieRadius = 20;

    /// <summary>推弯模具的高度（mm）。</summary>
    private const double PushDieHeight = 50;

    /// <summary>推弯模具回退时向外移动的距离（mm）。</summary>
    private const double RetractDistance = 150;

    /// <summary>圆管路径解算服务。</summary>
    private readonly ITubePathCalculator _pathCalculator;

    /// <summary>配方服务，用于提供可选配方列表。</summary>
    private readonly IRecipeService _recipeService;

    /// <summary>设备状态服务，实时模式下提供 PLC 数据。</summary>
    private readonly IMachineStateService _machineStateService;

    /// <summary>演示动画计时器（40 ms 一帧）。</summary>
    private readonly DispatcherTimer _animationTimer;

    /// <summary>圆管中心线的路径点集合，供 3D 视图绑定。</summary>
    private Point3DCollection _tubePoints = new();

    /// <summary>当前选中的配方。</summary>
    private BendRecipe? _selectedRecipe;

    /// <summary>当前成形流程进度（0~1）。</summary>
    private double _progress = 1.0;

    /// <summary>3D 视图中圆管的直径（mm）。</summary>
    private double _tubeDiameter = 25;

    /// <summary>是否显示机床部件。</summary>
    private bool _showMachine = true;

    /// <summary>是否使用 PLC 实时数据驱动演示。</summary>
    private bool _useLiveData;

    /// <summary>当前设备状态快照。</summary>
    private MachineStateSnapshot _snapshot;

    /// <summary>推弯模具圆盘的原点坐标（供 TruncatedConeVisual3D 绑定）。</summary>
    private Point3D _pushDieOrigin = new(600, -30, -25);

    /// <summary>黑色弯模圆盘的原点坐标，随配方折弯半径变化。</summary>
    private Point3D _bendDieOrigin = new(600, 60, -30);

    /// <summary>黑色弯模圆盘半径，等于折弯半径减管半径，避免管料嵌入模具。</summary>
    private double _bendDieRadius = 47.5;

    /// <summary>接料台的变换（绕折弯中心旋转，跟随物料弧度）。</summary>
    private Transform3D _receivingTableTransform = Transform3D.Identity;

    /// <summary>状态提示文字，描述当前所处工艺阶段。</summary>
    private string _statusMessage = "Recipe loaded; ready to play the bending demo.";

    /// <summary>
    /// 创建 ViewModel：加载配方、注册命令并构建初始场景。
    /// </summary>
    /// <param name="pathCalculator">圆管路径解算服务。</param>
    /// <param name="recipeService">配方服务。</param>
    /// <param name="machineStateService">设备状态服务。</param>
    public BendSimulationViewModel(
        ITubePathCalculator pathCalculator,
        IRecipeService recipeService,
        IMachineStateService machineStateService)
    {
        _pathCalculator = pathCalculator;
        _recipeService = recipeService;
        _machineStateService = machineStateService;
        _snapshot = machineStateService.Current;

        Recipes = new ObservableCollection<BendRecipe>(_recipeService.Recipes);
        _selectedRecipe = Recipes.FirstOrDefault();

        _animationTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _animationTimer.Tick += OnAnimationTick;

        PlayCommand = new DelegateCommand(Play, CanPlay);
        PauseCommand = new DelegateCommand(Pause, () => _animationTimer.IsEnabled);
        ResetCommand = new DelegateCommand(Reset);

        _recipeService.Changed += OnRecipesChanged;
        _machineStateService.StateChanged += OnMachineStateChanged;

        RebuildScene();
    }

    /// <summary>可选配方集合，供下拉框绑定。</summary>
    public ObservableCollection<BendRecipe> Recipes { get; }

    /// <summary>当前选中的配方，切换后自动复位演示。</summary>
    public BendRecipe? SelectedRecipe
    {
        get => _selectedRecipe;
        set
        {
            if (SetProperty(ref _selectedRecipe, value))
            {
                Reset();
                RaiseCommands();
            }
        }
    }

    /// <summary>圆管中心线路径点集合，供 3D 视图绑定。</summary>
    public Point3DCollection TubePoints
    {
        get => _tubePoints;
        private set => SetProperty(ref _tubePoints, value);
    }

    /// <summary>3D 视图中圆管的直径（mm）。</summary>
    public double TubeDiameter
    {
        get => _tubeDiameter;
        private set => SetProperty(ref _tubeDiameter, value);
    }

    /// <summary>当前成形流程进度（0~1），覆盖送料、抵料、折弯与回退全过程。</summary>
    public double Progress
    {
        get => _progress;
        set
        {
            if (SetProperty(ref _progress, Math.Clamp(value, 0, 1)))
            {
                RebuildScene();
                RaiseCommands();
            }
        }
    }

    /// <summary>是否显示机床部件（机架、滚轮、弯模、推弯模具、接料台）。</summary>
    public bool ShowMachine
    {
        get => _showMachine;
        set => SetProperty(ref _showMachine, value);
    }

    /// <summary>是否使用 PLC 实时数据驱动演示；开启后禁止播放动画。</summary>
    public bool UseLiveData
    {
        get => _useLiveData;
        set
        {
            if (SetProperty(ref _useLiveData, value))
            {
                if (value)
                {
                    Pause();
                }

                StatusMessage = value
                    ? "Live mode: mechanism and tube progress are driven by PLC state."
                    : "Demo mode: play or drag the progress to view bend forming.";
                RebuildScene();
                RaiseCommands();
            }
        }
    }

    /// <summary>是否为演示模式（与 <see cref="UseLiveData"/> 互为反值）。</summary>
    public bool IsDemoMode
    {
        get => !_useLiveData;
        set => UseLiveData = !value;
    }

    /// <summary>当前设备状态快照（实时模式下的数据来源）。</summary>
    public MachineStateSnapshot Snapshot
    {
        get => _snapshot;
        private set => SetProperty(ref _snapshot, value);
    }

    /// <summary>推弯模具圆盘的原点坐标。</summary>
    public Point3D PushDieOrigin
    {
        get => _pushDieOrigin;
        private set => SetProperty(ref _pushDieOrigin, value);
    }

    /// <summary>黑色弯模圆盘的原点坐标。</summary>
    public Point3D BendDieOrigin
    {
        get => _bendDieOrigin;
        private set => SetProperty(ref _bendDieOrigin, value);
    }

    /// <summary>黑色弯模圆盘半径。</summary>
    public double BendDieRadius
    {
        get => _bendDieRadius;
        private set => SetProperty(ref _bendDieRadius, value);
    }

    /// <summary>接料台变换：绕折弯中心随折弯角度同步旋转。</summary>
    public Transform3D ReceivingTableTransform
    {
        get => _receivingTableTransform;
        private set => SetProperty(ref _receivingTableTransform, value);
    }

    /// <summary>状态提示文字，描述当前所处工艺阶段。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>模式文字：“实时”或“演示”。</summary>
    public string ModeText => UseLiveData ? "Live" : "Demo";

    /// <summary>播放演示的命令。</summary>
    public DelegateCommand PlayCommand { get; }

    /// <summary>暂停演示的命令。</summary>
    public DelegateCommand PauseCommand { get; }

    /// <summary>复位演示的命令。</summary>
    public DelegateCommand ResetCommand { get; }

    /// <summary>页面销毁时停止动画并解除事件订阅。</summary>
    public void Destroy()
    {
        _animationTimer.Stop();
        _animationTimer.Tick -= OnAnimationTick;
        _recipeService.Changed -= OnRecipesChanged;
        _machineStateService.StateChanged -= OnMachineStateChanged;
    }

    /// <summary>判断是否允许播放演示：需为演示模式、未在播放且已选择配方。</summary>
    private bool CanPlay() => !UseLiveData && !_animationTimer.IsEnabled && SelectedRecipe is not null;

    /// <summary>开始播放折弯演示；已播放完毕时从头开始。</summary>
    private void Play()
    {
        if (Progress >= 1)
        {
            Progress = 0;
        }

        _animationTimer.Start();
        StatusMessage = "Demonstrating tube bend forming.";
        RaiseCommands();
    }

    /// <summary>暂停折弯演示。</summary>
    private void Pause()
    {
        _animationTimer.Stop();
        StatusMessage = "Demo paused.";
        RaiseCommands();
    }

    /// <summary>复位演示：停止动画并把进度归零。</summary>
    private void Reset()
    {
        _animationTimer.Stop();
        Progress = 0;
        StatusMessage = "Demo reset; ready to play again.";
        RaiseCommands();
    }

    /// <summary>动画帧回调：按固定步长推进进度，到 100% 时自动停止。</summary>
    private void OnAnimationTick(object? sender, EventArgs e)
    {
        Progress = Math.Min(1, Progress + 0.008);
        if (Progress >= 1)
        {
            _animationTimer.Stop();
            StatusMessage = "Bending demo complete.";
            RaiseCommands();
        }
    }

    /// <summary>按当前进度重建 3D 场景：解算圆管路径并更新各机构位姿。</summary>
    private void RebuildScene()
    {
        if (SelectedRecipe is null)
        {
            TubePoints = new Point3DCollection();
            return;
        }

        var effectiveProgress = Progress;
        if (UseLiveData)
        {
            var total = Math.Max(1, SelectedRecipe.TotalLength);
            effectiveProgress = Math.Clamp(Snapshot.XPosition / total, 0, 1);
        }

        var timeline = ComputeTimeline(SelectedRecipe, effectiveProgress);
        var result = _pathCalculator.Calculate(SelectedRecipe, timeline.BendFraction);
        var points = new Point3DCollection();
        foreach (var point in result.Points)
        {
            points.Add(new Point3D(
                point.X + timeline.FeedOffsetX,
                point.Y,
                point.Z));
        }

        TubePoints = points;

        var tubeDiameter = Math.Max(1, SelectedRecipe.TubeDiameter);
        var tubeRadius = tubeDiameter / 2.0;
        var bendStep = SelectedRecipe.Steps.FirstOrDefault(step => Math.Abs(step.BendAngle) > 0.01);
        var bendRadius = bendStep is not null && bendStep.ToolRadius > 0
            ? bendStep.ToolRadius
            : SelectedRecipe.BendRadius > 0
                ? SelectedRecipe.BendRadius
                : tubeDiameter * 1.5;
        bendRadius = Math.Max(tubeRadius + 1, bendRadius);

        // 黑色弯模与弯弧同心：弧心位于 (总长/2, 折弯半径)，
        // 模具半径取折弯半径减管半径，使管料外缘刚好贴合模具表面。
        var bendCenterX = Math.Max(1, SelectedRecipe.TotalLength) / 2.0;
        BendDieOrigin = new Point3D(bendCenterX, bendRadius, -PushDieHeight / 2.0);
        BendDieRadius = Math.Max(5, bendRadius - tubeRadius);

        TubeDiameter = tubeDiameter;
        PushDieOrigin = timeline.PushDieOrigin;
        ReceivingTableTransform = timeline.ReceivingTableTransform;
        StatusMessage = timeline.StageMessage;
    }

    /// <summary>
    /// 按进度计算送料偏移、折弯比例、推弯模具位置与接料台变换，并返回当前阶段提示文字。
    /// </summary>
    /// <param name="recipe">当前配方，提供管径、总长与折弯半径。</param>
    /// <param name="progress">流程进度（0~1）。</param>
    /// <returns>该进度下的流程时间线。</returns>
    private static ProcessTimeline ComputeTimeline(BendRecipe recipe, double progress)
    {
        var p = Math.Clamp(progress, 0, 1);
        var totalLength = Math.Max(1, recipe.TotalLength);
        var tubeRadius = Math.Max(1, recipe.TubeDiameter) / 2.0;

        var bendStep = recipe.Steps.FirstOrDefault(step => Math.Abs(step.BendAngle) > 0.01);
        var bendRadius = bendStep is not null && bendStep.ToolRadius > 0
            ? bendStep.ToolRadius
            : Math.Max(recipe.TubeDiameter * 1.5, 1);
        var maxBendAngle = bendStep is not null
            ? recipe.Steps.Sum(step => Math.Abs(step.BendAngle))
            : 180;

        var bendCenterX = totalLength / 2.0;
        var bendCenterY = bendRadius;
        var contactRadius = bendRadius + tubeRadius + PushDieRadius;
        var farRadius = contactRadius + RetractDistance;

        var feedOffsetX = 0.0;
        var bendFraction = 0.0;
        var bendAngleDeg = 0.0;
        var radialDistance = farRadius;
        var radialAngleDeg = -90.0;
        string stageMessage;

        if (p <= FeedEndProgress)
        {
            var t = FeedEndProgress <= 0 ? 1 : p / FeedEndProgress;
            feedOffsetX = -FeedDistance * (1 - t);
            stageMessage = $"Feeding: 4 feeding rollers move the tube to the bending position ({t:P0}).";
        }
        else if (p <= ApproachEndProgress)
        {
            var t = (p - FeedEndProgress) / (ApproachEndProgress - FeedEndProgress);
            radialDistance = Lerp(farRadius, contactRadius, Smooth(t));
            stageMessage = "Push-bending mold advances and contacts the tube.";
        }
        else if (p <= BendEndProgress)
        {
            var t = (p - ApproachEndProgress) / (BendEndProgress - ApproachEndProgress);
            bendFraction = t;
            bendAngleDeg = maxBendAngle * t;
            radialDistance = contactRadius;
            radialAngleDeg = -90 + bendAngleDeg;
            stageMessage = $"Bending: push-bending mold contacts and bends the tube; current angle {bendAngleDeg:F0}°.";
        }
        else
        {
            var t = (p - BendEndProgress) / Math.Max(1e-6, 1 - BendEndProgress);
            bendFraction = 1;
            bendAngleDeg = maxBendAngle;
            radialDistance = Lerp(contactRadius, farRadius, Smooth(t));
            radialAngleDeg = -90 + bendAngleDeg;
            stageMessage = t >= 0.999
                ? "Bending finished: the tube is formed into a U shape and the push-bending mold has retracted."
                : "Bending complete; push-bending mold retracted.";
        }

        var rad = radialAngleDeg * Math.PI / 180.0;
        var dieX = bendCenterX + radialDistance * Math.Cos(rad);
        var dieY = bendCenterY + radialDistance * Math.Sin(rad);
        var dieOrigin = new Point3D(dieX, dieY, -PushDieHeight / 2.0);

        // 接料台绕管料中心线（弯弧起点所在高度）旋转，跟随弯弧出口同步摆动。
        // 旋转中心使用弯弧中心 X 与管料中心线 Y=0，避免接料台转到送料滚轮一侧。
        var rotation = new AxisAngleRotation3D(new Vector3D(0, 0, 1), bendAngleDeg);
        var receivingTransform = new RotateTransform3D(
            rotation,
            new Point3D(bendCenterX, 0, 0));
        receivingTransform.Freeze();

        return new ProcessTimeline(
            feedOffsetX,
            bendFraction,
            dieOrigin,
            receivingTransform,
            stageMessage);
    }

    /// <summary>线性插值。</summary>
    /// <param name="from">起始值。</param>
    /// <param name="to">目标值。</param>
    /// <param name="t">插值系数（0~1）。</param>
    /// <returns>插值结果。</returns>
    private static double Lerp(double from, double to, double t) => from + (to - from) * t;

    /// <summary>平滑插值（smoothstep），用于机构启停的缓动。</summary>
    /// <param name="t">插值系数（0~1）。</param>
    /// <returns>缓动后的插值系数。</returns>
    private static double Smooth(double t)
    {
        var clamped = Math.Clamp(t, 0, 1);
        return clamped * clamped * (3 - 2 * clamped);
    }

    /// <summary>配方集合变化回调：刷新列表并保持选中项。</summary>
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

            RebuildScene();
            RaiseCommands();
        });
    }

    /// <summary>设备状态变化回调：实时模式下刷新场景。</summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="snapshot">新的设备状态快照。</param>
    private void OnMachineStateChanged(object? sender, MachineStateSnapshot snapshot)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            Snapshot = snapshot;
            if (UseLiveData)
            {
                RebuildScene();
            }
        });
    }

    /// <summary>刷新命令可用状态与模式文字。</summary>
    private void RaiseCommands()
    {
        PlayCommand.RaiseCanExecuteChanged();
        PauseCommand.RaiseCanExecuteChanged();
        RaisePropertyChanged(nameof(ModeText));
        RaisePropertyChanged(nameof(IsDemoMode));
    }

    /// <summary>流程时间线：描述某一进度下送料、折弯与各机构的目标位姿。</summary>
    /// <param name="FeedOffsetX">送料阶段管料的 X 方向偏移量（mm）。</param>
    /// <param name="BendFraction">当前折弯比例（0~1），供路径解算使用。</param>
    /// <param name="PushDieOrigin">推弯模具圆盘原点坐标。</param>
    /// <param name="ReceivingTableTransform">接料台变换（绕折弯中心旋转）。</param>
    /// <param name="StageMessage">当前阶段的文字提示。</param>
    private sealed record ProcessTimeline(
        double FeedOffsetX,
        double BendFraction,
        Point3D PushDieOrigin,
        Transform3D ReceivingTableTransform,
        string StageMessage);
}
