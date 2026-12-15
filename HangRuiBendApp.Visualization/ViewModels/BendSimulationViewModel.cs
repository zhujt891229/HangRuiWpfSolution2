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

public sealed class BendSimulationViewModel : BindableBase, IDestructible
{
    private const double FeedEndProgress = 0.25;
    private const double ApproachEndProgress = 0.33;
    private const double BendEndProgress = 0.83;
    private const double FeedDistance = 500;
    private const double PushDieRadius = 20;
    private const double PushDieHeight = 50;
    private const double RetractDistance = 150;

    private readonly ITubePathCalculator _pathCalculator;
    private readonly IRecipeService _recipeService;
    private readonly IMachineStateService _machineStateService;
    private readonly DispatcherTimer _animationTimer;

    private Point3DCollection _tubePoints = new();
    private BendRecipe? _selectedRecipe;
    private double _progress = 1.0;
    private double _tubeDiameter = 25;
    private bool _showMachine = true;
    private bool _useLiveData;
    private MachineStateSnapshot _snapshot;
    private Point3D _pushDieOrigin = new(600, -30, -25);
    private Transform3D _receivingTableTransform = Transform3D.Identity;
    private string _statusMessage = "已加载配方，可播放折弯演示。";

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

    public ObservableCollection<BendRecipe> Recipes { get; }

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

    public Point3DCollection TubePoints
    {
        get => _tubePoints;
        private set => SetProperty(ref _tubePoints, value);
    }

    public double TubeDiameter
    {
        get => _tubeDiameter;
        private set => SetProperty(ref _tubeDiameter, value);
    }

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

    public bool ShowMachine
    {
        get => _showMachine;
        set => SetProperty(ref _showMachine, value);
    }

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
                    ? "实时模式：机构与圆管进度由 PLC 状态驱动。"
                    : "演示模式：可播放或拖动进度查看折弯成形。";
                RebuildScene();
                RaiseCommands();
            }
        }
    }

    public bool IsDemoMode
    {
        get => !_useLiveData;
        set => UseLiveData = !value;
    }

    public MachineStateSnapshot Snapshot
    {
        get => _snapshot;
        private set => SetProperty(ref _snapshot, value);
    }

    public Point3D PushDieOrigin
    {
        get => _pushDieOrigin;
        private set => SetProperty(ref _pushDieOrigin, value);
    }

    public Transform3D ReceivingTableTransform
    {
        get => _receivingTableTransform;
        private set => SetProperty(ref _receivingTableTransform, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string ModeText => UseLiveData ? "实时" : "演示";

    public DelegateCommand PlayCommand { get; }

    public DelegateCommand PauseCommand { get; }

    public DelegateCommand ResetCommand { get; }

    public void Destroy()
    {
        _animationTimer.Stop();
        _animationTimer.Tick -= OnAnimationTick;
        _recipeService.Changed -= OnRecipesChanged;
        _machineStateService.StateChanged -= OnMachineStateChanged;
    }

    private bool CanPlay() => !UseLiveData && !_animationTimer.IsEnabled && SelectedRecipe is not null;

    private void Play()
    {
        if (Progress >= 1)
        {
            Progress = 0;
        }

        _animationTimer.Start();
        StatusMessage = "正在演示圆管折弯成形。";
        RaiseCommands();
    }

    private void Pause()
    {
        _animationTimer.Stop();
        StatusMessage = "演示已暂停。";
        RaiseCommands();
    }

    private void Reset()
    {
        _animationTimer.Stop();
        Progress = 0;
        StatusMessage = "演示已复位，可重新播放。";
        RaiseCommands();
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        Progress = Math.Min(1, Progress + 0.008);
        if (Progress >= 1)
        {
            _animationTimer.Stop();
            StatusMessage = "折弯演示完成。";
            RaiseCommands();
        }
    }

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
        TubeDiameter = Math.Max(1, SelectedRecipe.TubeDiameter);
        PushDieOrigin = timeline.PushDieOrigin;
        ReceivingTableTransform = timeline.ReceivingTableTransform;
        StatusMessage = timeline.StageMessage;
    }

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
            stageMessage = $"送料中：4 组送料滚轮将管料送至折弯位置（{t:P0}）。";
        }
        else if (p <= ApproachEndProgress)
        {
            var t = (p - FeedEndProgress) / (ApproachEndProgress - FeedEndProgress);
            radialDistance = Lerp(farRadius, contactRadius, Smooth(t));
            stageMessage = "推弯模具前进，抵住管料。";
        }
        else if (p <= BendEndProgress)
        {
            var t = (p - ApproachEndProgress) / (BendEndProgress - ApproachEndProgress);
            bendFraction = t;
            bendAngleDeg = maxBendAngle * t;
            radialDistance = contactRadius;
            radialAngleDeg = -90 + bendAngleDeg;
            stageMessage = $"折弯中：推弯模具抵住管料推弯，当前角度 {bendAngleDeg:F0}°。";
        }
        else
        {
            var t = (p - BendEndProgress) / Math.Max(1e-6, 1 - BendEndProgress);
            bendFraction = 1;
            bendAngleDeg = maxBendAngle;
            radialDistance = Lerp(contactRadius, farRadius, Smooth(t));
            radialAngleDeg = -90 + bendAngleDeg;
            stageMessage = t >= 0.999
                ? "折弯结束：管料已成形为 U 型，推弯模具已回退。"
                : "折弯完成，推弯模具回退。";
        }

        var rad = radialAngleDeg * Math.PI / 180.0;
        var dieX = bendCenterX + radialDistance * Math.Cos(rad);
        var dieY = bendCenterY + radialDistance * Math.Sin(rad);
        var dieOrigin = new Point3D(dieX, dieY, -PushDieHeight / 2.0);

        var rotation = new AxisAngleRotation3D(new Vector3D(0, 0, 1), bendAngleDeg);
        var receivingTransform = new RotateTransform3D(
            rotation,
            new Point3D(bendCenterX, bendCenterY, 0));
        receivingTransform.Freeze();

        return new ProcessTimeline(
            feedOffsetX,
            bendFraction,
            dieOrigin,
            receivingTransform,
            stageMessage);
    }

    private static double Lerp(double from, double to, double t) => from + (to - from) * t;

    private static double Smooth(double t)
    {
        var clamped = Math.Clamp(t, 0, 1);
        return clamped * clamped * (3 - 2 * clamped);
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

            RebuildScene();
            RaiseCommands();
        });
    }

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

    private void RaiseCommands()
    {
        PlayCommand.RaiseCanExecuteChanged();
        PauseCommand.RaiseCanExecuteChanged();
        RaisePropertyChanged(nameof(ModeText));
        RaisePropertyChanged(nameof(IsDemoMode));
    }

    private sealed record ProcessTimeline(
        double FeedOffsetX,
        double BendFraction,
        Point3D PushDieOrigin,
        Transform3D ReceivingTableTransform,
        string StageMessage);
}
