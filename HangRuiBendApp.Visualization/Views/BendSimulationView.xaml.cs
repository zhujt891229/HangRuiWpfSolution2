using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HangRuiBendApp.Visualization.ViewModels;
using HelixToolkit.Wpf;

namespace HangRuiBendApp.Visualization.Views;

public partial class BendSimulationView : UserControl
{
    private const double RollerCenterOffset = 54;
    private const double RollerOuterRadius = 50;
    private const double RollerGrooveRadius = 13;
    private const double RollerHalfHeight = 22;
    private static readonly double[] RollerPositionsX = { 100, 220, 340, 460 };

    private readonly Visual3D[] _machineVisuals;
    private readonly Point3D _defaultCameraPosition;
    private readonly Vector3D _defaultLookDirection;
    private readonly Vector3D _defaultUpDirection;
    private readonly double _defaultFieldOfView;
    private BendSimulationViewModel? _viewModel;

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

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachViewModel(DataContext as BendSimulationViewModel);
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        AttachViewModel(e.NewValue as BendSimulationViewModel);
    }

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

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BendSimulationViewModel.ShowMachine))
        {
            UpdateMachineVisibility();
        }
    }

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
