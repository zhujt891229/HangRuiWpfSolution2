using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HangRuiBendApp.Visualization.ViewModels;
using HelixToolkit.Wpf;

namespace HangRuiBendApp.Visualization.Views;

/// <summary>
/// 折弯 3D 演示视图：承载 HelixToolkit 三维场景，负责生成带半圆凹槽的送料滚轮网格、
/// 控制机床部件显隐并提供视角复位功能。
/// </summary>
public partial class BendSimulationView : UserControl
{
    /// <summary>送料滚轮圆盘中心到管料中心的水平距离（mm）。</summary>
    private const double RollerCenterOffset = 54;

    /// <summary>送料滚轮圆盘的外半径（mm）。</summary>
    private const double RollerOuterRadius = 50;

    /// <summary>送料滚轮凹槽半径（mm），略大于管料半径以便夹持。</summary>
    private const double RollerGrooveRadius = 13;

    /// <summary>送料滚轮圆盘的半高（mm）。</summary>
    private const double RollerHalfHeight = 22;

    /// <summary>4 组送料滚轮沿 X 方向的位置（mm），紧邻折弯工位布置。</summary>
    private static readonly double[] RollerPositionsX = { 100, 220, 340, 460 };

    /// <summary>受“显示机床”开关控制的 3D 元素集合。</summary>
    private readonly Visual3D[] _machineVisuals;

    /// <summary>复位视角时使用的相机位置。</summary>
    private readonly Point3D _defaultCameraPosition;

    /// <summary>复位视角时使用的观察方向。</summary>
    private readonly Vector3D _defaultLookDirection;

    /// <summary>复位视角时使用的上方向。</summary>
    private readonly Vector3D _defaultUpDirection;

    /// <summary>复位视角时使用的视场角（度）。</summary>
    private readonly double _defaultFieldOfView;

    /// <summary>当前绑定的 ViewModel，用于响应机床显隐变化。</summary>
    private BendSimulationViewModel? _viewModel;

    /// <summary>创建视图：初始化界面、生成送料滚轮并记录默认相机参数。</summary>
    public BendSimulationView()
    {
        InitializeComponent();
        BuildFeedRollers();
        _machineVisuals = new Visual3D[]
        {
            MachineBed,
            FeedRollerRail,
            FeedRollers,
            BendDie,
            PushDie,
            ReceivingTable
        };

        if (Viewport.Camera is PerspectiveCamera camera)
        {
            _defaultCameraPosition = camera.Position;
            _defaultLookDirection = camera.LookDirection;
            _defaultUpDirection = camera.UpDirection;
            _defaultFieldOfView = camera.FieldOfView;
        }
        else
        {
            _defaultCameraPosition = new Point3D(1030, -1780, 1300);
            _defaultLookDirection = new Vector3D(-650, 1800, -1300);
            _defaultUpDirection = new Vector3D(0, 0, 1);
            _defaultFieldOfView = 45;
        }

        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
    }

    /// <summary>“复位视角”按钮事件：把相机恢复到默认位置与朝向。</summary>
    /// <param name="sender">事件发送方（按钮）。</param>
    /// <param name="e">路由事件参数。</param>
    private void ResetView_Click(object sender, RoutedEventArgs e)
    {
        if (Viewport.Camera is PerspectiveCamera camera)
        {
            camera.Position = _defaultCameraPosition;
            camera.LookDirection = _defaultLookDirection;
            camera.UpDirection = _defaultUpDirection;
            camera.FieldOfView = _defaultFieldOfView;
        }
    }

    /// <summary>视图加载完成事件：绑定 ViewModel。</summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">路由事件参数。</param>
    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachViewModel(DataContext as BendSimulationViewModel);
    }

    /// <summary>DataContext 变化事件：切换绑定到新的 ViewModel。</summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">依赖属性变化参数。</param>
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        AttachViewModel(e.NewValue as BendSimulationViewModel);
    }

    /// <summary>
    /// 绑定 ViewModel：先解除旧订阅再建立新订阅，并同步机床部件显隐状态。
    /// </summary>
    /// <param name="viewModel">新的 ViewModel，可为空。</param>
    private void AttachViewModel(BendSimulationViewModel? viewModel)
    {
        if (ReferenceEquals(_viewModel, viewModel))
        {
            return;
        }

        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _viewModel = viewModel;

        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        UpdateMachineVisibility();
    }

    /// <summary>ViewModel 属性变化回调：机床显隐开关变化时同步场景内容。</summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="e">属性变化参数。</param>
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BendSimulationViewModel.ShowMachine))
        {
            UpdateMachineVisibility();
        }
    }

    /// <summary>按开关状态把机床部件加入或移出 3D 视口。</summary>
    private void UpdateMachineVisibility()
    {
        var show = _viewModel?.ShowMachine ?? true;
        foreach (var visual in _machineVisuals)
        {
            if (show && !Viewport.Children.Contains(visual))
            {
                Viewport.Children.Add(visual);
            }
            else if (!show && Viewport.Children.Contains(visual))
            {
                Viewport.Children.Remove(visual);
            }
        }
    }

    /// <summary>生成 4 组送料滚轮：每组包含左右两个带半圆凹槽的圆盘。</summary>
    private void BuildFeedRollers()
    {
        var material = FindResource("RollerMaterial") as Material
            ?? new DiffuseMaterial(Brushes.SteelBlue);
        var profile = BuildRollerProfile();

        foreach (var x in RollerPositionsX)
        {
            FeedRollers.Children.Add(CreateRollerDisc(x, -RollerCenterOffset, profile, material));
            FeedRollers.Children.Add(CreateRollerDisc(x, RollerCenterOffset, profile, material));
        }
    }

    /// <summary>
    /// 计算滚轮圆盘的回转截面：上下为凸缘，中间为半径可容料的半圆凹槽。
    /// </summary>
    /// <returns>截面点集合，元素为（半径, 高度）。</returns>
    private static IReadOnlyList<(double Radius, double Z)> BuildRollerProfile()
    {
        var flangeOffset = RollerCenterOffset - RollerOuterRadius;
        var grooveHalfWidth = Math.Sqrt(
            Math.Max(0, RollerGrooveRadius * RollerGrooveRadius - flangeOffset * flangeOffset));
        const int grooveSteps = 12;

        var profile = new List<(double Radius, double Z)>
        {
            (RollerOuterRadius, -RollerHalfHeight)
        };

        for (var i = 0; i <= grooveSteps; i++)
        {
            var z = -grooveHalfWidth + 2 * grooveHalfWidth * i / grooveSteps;
            var radius = RollerCenterOffset
                - Math.Sqrt(Math.Max(0, RollerGrooveRadius * RollerGrooveRadius - z * z));
            profile.Add((radius, z));
        }

        profile.Add((RollerOuterRadius, RollerHalfHeight));
        return profile;
    }

    /// <summary>
    /// 按回转截面生成单个滚轮圆盘网格（凹槽与凸缘一次成型）。
    /// </summary>
    /// <param name="centerX">圆盘中心的 X 坐标（mm）。</param>
    /// <param name="centerY">圆盘中心的 Y 坐标（mm），正负值分别位于管料两侧。</param>
    /// <param name="profile">回转截面点集合。</param>
    /// <param name="material">圆盘材质。</param>
    /// <returns>可直接加入场景的圆盘模型。</returns>
    private static ModelVisual3D CreateRollerDisc(
        double centerX,
        double centerY,
        IReadOnlyList<(double Radius, double Z)> profile,
        Material material)
    {
        const int segments = 48;
        var mesh = new MeshBuilder(false, false);

        for (var i = 0; i < segments; i++)
        {
            var a0 = 2 * Math.PI * i / segments;
            var a1 = 2 * Math.PI * (i + 1) / segments;
            var cos0 = Math.Cos(a0);
            var sin0 = Math.Sin(a0);
            var cos1 = Math.Cos(a1);
            var sin1 = Math.Sin(a1);

            for (var j = 0; j < profile.Count - 1; j++)
            {
                var (r0, z0) = profile[j];
                var (r1, z1) = profile[j + 1];
                var p00 = new Point3D(centerX + r0 * cos0, centerY + r0 * sin0, z0);
                var p01 = new Point3D(centerX + r0 * cos1, centerY + r0 * sin1, z0);
                var p10 = new Point3D(centerX + r1 * cos0, centerY + r1 * sin0, z1);
                var p11 = new Point3D(centerX + r1 * cos1, centerY + r1 * sin1, z1);
                mesh.AddQuad(p00, p01, p11, p10);
            }

            var topCenter = new Point3D(centerX, centerY, RollerHalfHeight);
            var top0 = new Point3D(
                centerX + RollerOuterRadius * cos0,
                centerY + RollerOuterRadius * sin0,
                RollerHalfHeight);
            var top1 = new Point3D(
                centerX + RollerOuterRadius * cos1,
                centerY + RollerOuterRadius * sin1,
                RollerHalfHeight);
            mesh.AddTriangle(topCenter, top0, top1);

            var bottomCenter = new Point3D(centerX, centerY, -RollerHalfHeight);
            var bottom0 = new Point3D(
                centerX + RollerOuterRadius * cos0,
                centerY + RollerOuterRadius * sin0,
                -RollerHalfHeight);
            var bottom1 = new Point3D(
                centerX + RollerOuterRadius * cos1,
                centerY + RollerOuterRadius * sin1,
                -RollerHalfHeight);
            mesh.AddTriangle(bottomCenter, bottom1, bottom0);
        }

        return new ModelVisual3D
        {
            Content = new GeometryModel3D(mesh.ToMesh(), material)
            {
                BackMaterial = material
            }
        };
    }
}
