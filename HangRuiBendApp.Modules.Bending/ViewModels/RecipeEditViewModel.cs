using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Localization;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 配方新增/编辑弹窗 ViewModel：维护管件参数、几何计算结果与推弯补偿。
/// </summary>
public sealed class RecipeEditViewModel : BindableBase
{
    private readonly IBendCompensationService _compensationService;
    private readonly BendRecipe? _source;
    private readonly bool _isNew;
    private readonly HashSet<string> _existingNames = new(StringComparer.OrdinalIgnoreCase);

    private bool _suppressNameChanged;
    private bool _nameEdited;
    private bool _suppressCompensationReset;

    private string _bendMode = "Push Bending";
    private string _material = string.Empty;
    private string _name = string.Empty;
    private double _totalLength;
    private double _tubeDiameter;
    private double _wallThickness;
    private double _bendRadius;
    private double _legLength;
    private double _bendArcLength;
    private double _compensationMeasurementSpan;
    private double _compensationD1;
    private double _compensationD2;
    private double _compensationAngleDegrees;
    private double _pushStrokeCompensation;
    private bool _isCompensationCalculated;
    private string _compensationStateText = "Not Calculated";
    private string _statusMessage = string.Empty;

    /// <summary>
    /// 创建配方编辑 ViewModel。
    /// </summary>
    /// <param name="source">编辑的配方；新增时传 null。</param>
    /// <param name="isNew">是否为新增模式。</param>
    /// <param name="compensationService">推弯补偿计算服务。</param>
    /// <param name="existingNames">已存在的配方名称，用于重名校验。</param>
    public RecipeEditViewModel(
        BendRecipe? source,
        bool isNew,
        IBendCompensationService compensationService,
        IEnumerable<string>? existingNames = null)
    {
        _source = source;
        _isNew = isNew;
        _compensationService = compensationService;
        foreach (var name in existingNames ?? Enumerable.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                _existingNames.Add(name.Trim());
            }
        }

        BendModes = new[] { "Push Bending", "Pull Bending" };
        CalculateCompensationCommand = new DelegateCommand(CalculateCompensation, () => IsPushBend);

        if (source is null)
        {
            _bendMode = "Push Bending";
            _material = "Q235";
            _totalLength = 1200;
            _tubeDiameter = 25;
            _wallThickness = 2;
            _bendRadius = 60;
        }
        else
        {
            _nameEdited = true;
            _bendMode = source.BendMode;
            _material = source.Material;
            _name = source.Name;
            _totalLength = source.TotalLength;
            _tubeDiameter = source.TubeDiameter;
            _wallThickness = source.WallThickness;
            _bendRadius = source.BendRadius > 0 ? source.BendRadius : source.CompensationBendRadius;
            _compensationMeasurementSpan = source.CompensationMeasurementSpan;
            _compensationD1 = source.CompensationD1;
            _compensationD2 = source.CompensationD2;
            _compensationAngleDegrees = source.CompensationAngleDegrees;
            _pushStrokeCompensation = source.PushStrokeCompensation;
            _isCompensationCalculated = source.IsCompensationCalculated;
            _compensationStateText = source.IsCompensationCalculated ? "Calculated" : "Not Calculated";
        }

        RecalculateGeometry();
        if (isNew)
        {
            UpdateGeneratedName();
        }
    }

    /// <summary>弹窗标题。</summary>
    public string Title => _isNew ? "Add Recipe" : "Edit Recipe";

    /// <summary>可选弯曲模式。</summary>
    public IReadOnlyList<string> BendModes { get; }

    /// <summary>当前是否为推弯模式。</summary>
    public bool IsPushBend => string.Equals(BendMode, "Push Bending", StringComparison.Ordinal);

    /// <summary>计算推弯补偿命令。</summary>
    public DelegateCommand CalculateCompensationCommand { get; }

    /// <summary>弯曲模式。</summary>
    public string BendMode
    {
        get => _bendMode;
        set
        {
            if (!SetProperty(ref _bendMode, value))
            {
                return;
            }

            RecalculateGeometry();
            UpdateGeneratedName();
            InvalidateCompensation();
            RaisePropertyChanged(nameof(IsPushBend));
            CalculateCompensationCommand.RaiseCanExecuteChanged();
        }
    }

    /// <summary>材质。</summary>
    public string Material
    {
        get => _material;
        set
        {
            if (!SetProperty(ref _material, value))
            {
                return;
            }

            UpdateGeneratedName();
        }
    }

    /// <summary>配方名称。</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (!SetProperty(ref _name, value))
            {
                return;
            }

            if (!_suppressNameChanged)
            {
                _nameEdited = true;
            }
        }
    }

    /// <summary>管件总长（mm）。</summary>
    public double TotalLength
    {
        get => _totalLength;
        set
        {
            if (!SetProperty(ref _totalLength, value))
            {
                return;
            }

            RecalculateGeometry();
            UpdateGeneratedName();
        }
    }

    /// <summary>管件直径（mm）。</summary>
    public double TubeDiameter
    {
        get => _tubeDiameter;
        set => SetProperty(ref _tubeDiameter, value);
    }

    /// <summary>管件壁厚（mm）。</summary>
    public double WallThickness
    {
        get => _wallThickness;
        set => SetProperty(ref _wallThickness, value);
    }

    /// <summary>折弯半径（mm）。</summary>
    public double BendRadius
    {
        get => _bendRadius;
        set
        {
            if (!SetProperty(ref _bendRadius, value))
            {
                return;
            }

            RecalculateGeometry();
            UpdateGeneratedName();
            InvalidateCompensation();
        }
    }

    /// <summary>单侧腿长（mm）。</summary>
    public double LegLength
    {
        get => _legLength;
        private set => SetProperty(ref _legLength, value);
    }

    /// <summary>弯曲弧长（mm）。</summary>
    public double BendArcLength
    {
        get => _bendArcLength;
        private set => SetProperty(ref _bendArcLength, value);
    }

    /// <summary>推弯补偿测量间距 L（mm）。</summary>
    public double CompensationMeasurementSpan
    {
        get => _compensationMeasurementSpan;
        set
        {
            if (SetProperty(ref _compensationMeasurementSpan, value))
            {
                InvalidateCompensation();
            }
        }
    }

    /// <summary>推弯补偿 D1（mm）。</summary>
    public double CompensationD1
    {
        get => _compensationD1;
        set
        {
            if (SetProperty(ref _compensationD1, value))
            {
                InvalidateCompensation();
            }
        }
    }

    /// <summary>推弯补偿 D2（mm）。</summary>
    public double CompensationD2
    {
        get => _compensationD2;
        set
        {
            if (SetProperty(ref _compensationD2, value))
            {
                InvalidateCompensation();
            }
        }
    }

    /// <summary>角度补偿（度）。</summary>
    public double CompensationAngleDegrees
    {
        get => _compensationAngleDegrees;
        private set => SetProperty(ref _compensationAngleDegrees, value);
    }

    /// <summary>额外推折长度（mm）。</summary>
    public double PushStrokeCompensation
    {
        get => _pushStrokeCompensation;
        private set => SetProperty(ref _pushStrokeCompensation, value);
    }

    /// <summary>推弯补偿是否已计算。</summary>
    public bool IsCompensationCalculated
    {
        get => _isCompensationCalculated;
        private set => SetProperty(ref _isCompensationCalculated, value);
    }

    /// <summary>推弯补偿状态文字。</summary>
    public string CompensationStateText
    {
        get => _compensationStateText;
        private set => SetProperty(ref _compensationStateText, value);
    }

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>
    /// 校验输入。
    /// </summary>
    /// <returns>通过校验返回 true。</returns>
    public bool Validate()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            StatusMessage = "Recipe name cannot be empty.";
            return false;
        }

        if (_existingNames.Contains(Name.Trim()))
        {
            StatusMessage = "Recipe name already exists. Please change it before saving.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(Material))
        {
            StatusMessage = "Material cannot be empty.";
            return false;
        }

        if (TotalLength <= 0 || TubeDiameter <= 0 || WallThickness <= 0 || BendRadius <= 0)
        {
            StatusMessage = "Length, diameter, wall thickness and bend radius must be greater than 0.";
            return false;
        }

        if (TotalLength <= BendArcLength)
        {
            StatusMessage = "Tube length must be greater than the bend arc length.";
            return false;
        }

        StatusMessage = string.Empty;
        return true;
    }

    /// <summary>
    /// 生成保存用的配方模型。
    /// </summary>
    /// <returns>配方模型。</returns>
    public BendRecipe ToRecipe()
    {
        var recipe = _source?.Clone() ?? new BendRecipe();
        if (_isNew)
        {
            recipe.Id = Guid.NewGuid().ToString("N");
        }

        recipe.Name = Name.Trim();
        recipe.BendMode = BendMode;
        recipe.Material = Material.Trim();
        recipe.TotalLength = TotalLength;
        recipe.TubeDiameter = TubeDiameter;
        recipe.WallThickness = WallThickness;
        recipe.BendRadius = BendRadius;
        recipe.LegLength = LegLength;
        recipe.BendArcLength = BendArcLength;
        recipe.CompensationMeasurementSpan = CompensationMeasurementSpan;
        recipe.CompensationD1 = CompensationD1;
        recipe.CompensationD2 = CompensationD2;
        recipe.CompensationBendRadius = BendRadius;
        recipe.CompensationAngleDegrees = IsPushBend ? CompensationAngleDegrees : 0;
        recipe.PushStrokeCompensation = IsPushBend ? PushStrokeCompensation : 0;
        recipe.PushBendingCompensation = IsPushBend && IsCompensationCalculated
            ? PushStrokeCompensation
            : 0;
        recipe.IsCompensationCalculated = IsPushBend && IsCompensationCalculated;
        recipe.CompensationCalculatedAt = recipe.IsCompensationCalculated ? DateTime.Now : null;

        // U 型弯用两个工步表达：第一腿 + 180° 弯弧，第二腿 + 0° 弯弧。
        // 两条腿长度均为 (总长 - 弯曲弧长) / 2，保证成形后两腿等长。
        recipe.Steps.Clear();
        recipe.Steps.Add(new BendProcessStep
        {
            StepNo = 1,
            SegmentLength = LegLength,
            BendAngle = 180,
            RotationAngle = 0,
            ToolRadius = BendRadius,
            Compensation = recipe.PushStrokeCompensation
        });
        recipe.Steps.Add(new BendProcessStep
        {
            StepNo = 2,
            SegmentLength = LegLength,
            BendAngle = 0,
            RotationAngle = 0,
            ToolRadius = BendRadius,
            Compensation = 0
        });

        return recipe;
    }

    /// <summary>计算腿长和弯曲弧长。</summary>
    private void RecalculateGeometry()
    {
        BendArcLength = Math.PI * Math.Max(0, BendRadius);
        LegLength = Math.Max(0, (TotalLength - BendArcLength) / 2d);
    }

    /// <summary>按规则生成配方名称。</summary>
    private void UpdateGeneratedName()
    {
        if (_nameEdited)
        {
            return;
        }

        _suppressNameChanged = true;
        var modePrefix = LocalizationManager.Translate(BendMode);
        Name = $"{modePrefix}-{Material}-{TotalLength:F0}-{BendRadius:F0}";
        _suppressNameChanged = false;
    }

    /// <summary>计算推弯补偿。</summary>
    private void CalculateCompensation()
    {
        var result = _compensationService.Calculate(new BendCompensationRequest
        {
            D1 = CompensationD1,
            D2 = CompensationD2,
            MeasurementSpan = CompensationMeasurementSpan,
            BendRadius = BendRadius
        });

        if (!result.IsSuccess)
        {
            StatusMessage = $"Compensation calculation failed: {result.ErrorMessage}";
            return;
        }

        _suppressCompensationReset = true;
        CompensationAngleDegrees = result.AngleCompensationDegrees;
        PushStrokeCompensation = result.ExtraPushLength;
        IsCompensationCalculated = true;
        CompensationStateText = "Calculated";
        _suppressCompensationReset = false;
        StatusMessage = $"Push-bending compensation calculated: angle compensation {result.AngleCompensationDegrees:F4}°, extra push length {result.ExtraPushLength:F3} mm.";
    }

    /// <summary>补偿输入变化后使结果失效。</summary>
    private void InvalidateCompensation()
    {
        if (_suppressCompensationReset || !IsCompensationCalculated)
        {
            return;
        }

        _suppressCompensationReset = true;
        IsCompensationCalculated = false;
        CompensationAngleDegrees = 0;
        PushStrokeCompensation = 0;
        CompensationStateText = "Not Calculated";
        _suppressCompensationReset = false;
        StatusMessage = "Compensation inputs changed; please recalculate.";
    }
}
