using System.Text.Json;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 基于 SQLite 的配方服务：完整配方以 JSON 保存，关键字段单独列存。
/// </summary>
public sealed class SqlSugarRecipeService : IRecipeService
{
    /// <summary>JSON 序列化配置。</summary>
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>本地数据库服务。</summary>
    private readonly ILocalDatabase _database;

    /// <summary>旧版 recipes.json 路径，仅用于首次迁移。</summary>
    private readonly string _legacyRecipePath;

    /// <summary>内存中的配方集合。</summary>
    private readonly List<BendRecipe> _recipes = new();

    /// <summary>
    /// 创建配方服务。
    /// </summary>
    /// <param name="database">本地数据库服务。</param>
    /// <param name="legacyRecipePath">旧配方文件路径；为空时使用运行目录 recipes.json。</param>
    public SqlSugarRecipeService(ILocalDatabase database, string? legacyRecipePath = null)
    {
        _database = database;
        _legacyRecipePath = string.IsNullOrWhiteSpace(legacyRecipePath)
            ? Path.Combine(AppContext.BaseDirectory, "recipes.json")
            : legacyRecipePath;
        Reload();
    }

    /// <inheritdoc />
    public IReadOnlyList<BendRecipe> Recipes => _recipes;

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public void Reload()
    {
        _recipes.Clear();

        var entities = _database.GetRecipes();
        if (entities.Count > 0)
        {
            foreach (var entity in entities)
            {
                var recipe = FromEntity(entity);
                if (recipe is not null)
                {
                    _recipes.Add(recipe);
                }
            }
        }
        else if (!TryLoadLegacyRecipes())
        {
            _recipes.Add(CreateDefaultRecipe());
        }

        foreach (var recipe in _recipes.Where(recipe => string.IsNullOrWhiteSpace(recipe.Id)))
        {
            recipe.Id = Guid.NewGuid().ToString("N");
        }

        if (_recipes.Count == 0)
        {
            _recipes.Add(CreateDefaultRecipe());
        }

        foreach (var recipe in _recipes)
        {
            EnsureGeometry(recipe);
        }

        Persist();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public bool IsNameExists(string name, string? excludeId = null)
    {
        var normalized = name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return false;
        }

        return _recipes.Any(item =>
            !string.Equals(item.Id, excludeId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(item.Name.Trim(), normalized, StringComparison.OrdinalIgnoreCase));
    }

    /// <inheritdoc />
    public void AddOrUpdate(BendRecipe recipe)
    {
        if (string.IsNullOrWhiteSpace(recipe.Name))
        {
            throw new InvalidOperationException("Recipe name cannot be empty.");
        }

        recipe.Name = recipe.Name.Trim();
        if (IsNameExists(recipe.Name, recipe.Id))
        {
            throw new InvalidOperationException("Recipe name already exists. Please change it before saving.");
        }

        if (Math.Abs(recipe.PushBendingCompensation) < 0.000001
            && Math.Abs(recipe.PushStrokeCompensation) > 0.000001)
        {
            recipe.PushBendingCompensation = recipe.PushStrokeCompensation;
        }

        var index = _recipes.FindIndex(item => item.Id == recipe.Id);
        if (index >= 0)
        {
            _recipes[index] = recipe;
        }
        else
        {
            _recipes.Add(recipe);
        }

        Persist();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Delete(string id)
    {
        _recipes.RemoveAll(item => item.Id == id);
        Persist();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>尝试从旧 recipes.json 迁移配方。</summary>
    /// <returns>迁移成功返回 true。</returns>
    private bool TryLoadLegacyRecipes()
    {
        if (!File.Exists(_legacyRecipePath))
        {
            return false;
        }

        try
        {
            var loaded = JsonSerializer.Deserialize<List<BendRecipe>>(
                File.ReadAllText(_legacyRecipePath), SerializerOptions);
            if (loaded is null || loaded.Count == 0)
            {
                return false;
            }

            foreach (var recipe in loaded)
            {
                EnsureGeometry(recipe);
                _recipes.Add(recipe);
            }

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>把数据库实体转换为配方模型。</summary>
    /// <param name="entity">配方实体。</param>
    /// <returns>配方模型；反序列化失败时返回 null。</returns>
    private static BendRecipe? FromEntity(RecipeEntity entity)
    {
        try
        {
            var recipe = JsonSerializer.Deserialize<BendRecipe>(entity.PayloadJson, SerializerOptions)
                         ?? new BendRecipe();

            recipe.Id = entity.Id;
            recipe.Name = entity.Name;
            recipe.BendMode = BendModeStorage.FromStored(entity.BendMode);
            recipe.Material = string.IsNullOrWhiteSpace(entity.Material) ? recipe.Material : entity.Material;
            recipe.TotalLength = FirstNonZero(entity.TotalLength, recipe.TotalLength);
            recipe.TubeDiameter = FirstNonZero(entity.TubeDiameter, recipe.TubeDiameter);
            recipe.WallThickness = FirstNonZero(entity.WallThickness, recipe.WallThickness);
            recipe.BendRadius = FirstNonZero(entity.BendRadius, recipe.BendRadius);
            recipe.LegLength = FirstNonZero(entity.LegLength, recipe.LegLength);
            recipe.BendArcLength = FirstNonZero(entity.BendArcLength, recipe.BendArcLength);

            if (recipe.BendRadius <= 0)
            {
                recipe.BendRadius = FirstNonZero(recipe.CompensationBendRadius, 60);
            }

            recipe.CompensationMeasurementSpan = FirstNonZero(entity.CompensationMeasurementSpan, recipe.CompensationMeasurementSpan);
            recipe.CompensationD1 = FirstNonZero(entity.CompensationD1, recipe.CompensationD1);
            recipe.CompensationD2 = FirstNonZero(entity.CompensationD2, recipe.CompensationD2);
            recipe.CompensationAngleDegrees = FirstNonZero(entity.CompensationAngleDegrees, recipe.CompensationAngleDegrees);
            recipe.PushStrokeCompensation = FirstNonZero(entity.PushStrokeCompensation, recipe.PushStrokeCompensation);
            recipe.PushBendingCompensation = FirstNonZero(
                entity.PushBendingCompensation,
                FirstNonZero(recipe.PushBendingCompensation, recipe.PushStrokeCompensation));
            recipe.IsCompensationCalculated = entity.IsCompensationCalculated || recipe.IsCompensationCalculated;
            recipe.CompensationCalculatedAt = entity.CompensationCalculatedAt ?? recipe.CompensationCalculatedAt;
            recipe.CompensationBendRadius = recipe.BendRadius;

            if (recipe.BendArcLength <= 0)
            {
                recipe.BendArcLength = Math.PI * recipe.BendRadius;
            }

            if (recipe.LegLength <= 0 && recipe.TotalLength > recipe.BendArcLength)
            {
                recipe.LegLength = (recipe.TotalLength - recipe.BendArcLength) / 2d;
            }

            return recipe;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// 数据库旧行可能没有新字段，优先使用非 0 的实体值。
    /// </summary>
    /// <param name="entityValue">数据库值。</param>
    /// <param name="fallback">旧 JSON 中的值。</param>
    /// <returns>优先使用的值。</returns>
    private static double FirstNonZero(double entityValue, double fallback)
    {
        return Math.Abs(entityValue) > 0.000001 ? entityValue : fallback;
    }

    /// <summary>
    /// 为旧配方补齐折弯半径、腿长和弯曲弧长。
    /// </summary>
    /// <param name="recipe">待补算的配方。</param>
    private static void EnsureGeometry(BendRecipe recipe)
    {
        if (recipe.BendRadius <= 0)
        {
            recipe.BendRadius = recipe.CompensationBendRadius > 0
                ? recipe.CompensationBendRadius
                : 60;
        }

        recipe.CompensationBendRadius = recipe.BendRadius;

        if (recipe.BendArcLength <= 0)
        {
            recipe.BendArcLength = Math.PI * recipe.BendRadius;
        }

        if (recipe.LegLength <= 0 && recipe.TotalLength > recipe.BendArcLength)
        {
            recipe.LegLength = (recipe.TotalLength - recipe.BendArcLength) / 2d;
        }

        // U 型弯统一重建为等长双工步：第一腿 + 180° 弯，第二腿 + 0° 弯。
        // 旧配方的工步长度未按弧长修正，这里按当前几何字段重建，保证两腿等长。
        var bendStep = recipe.Steps.FirstOrDefault(step => Math.Abs(step.BendAngle) > 0.01);
        if (bendStep is not null && recipe.LegLength > 0)
        {
            var compensation = bendStep.Compensation;
            recipe.Steps.Clear();
            recipe.Steps.Add(new BendProcessStep
            {
                StepNo = 1,
                SegmentLength = recipe.LegLength,
                BendAngle = 180,
                RotationAngle = 0,
                ToolRadius = recipe.BendRadius,
                Compensation = compensation
            });
            recipe.Steps.Add(new BendProcessStep
            {
                StepNo = 2,
                SegmentLength = recipe.LegLength,
                BendAngle = 0,
                RotationAngle = 0,
                ToolRadius = recipe.BendRadius,
                Compensation = 0
            });
        }
    }

    /// <summary>把配方模型转换为数据库实体。</summary>
    /// <param name="recipe">配方模型。</param>
    /// <returns>配方实体。</returns>
    private static RecipeEntity ToEntity(BendRecipe recipe)
    {
        return new RecipeEntity
        {
            Id = recipe.Id,
            Name = recipe.Name,
            BendMode = BendModeStorage.ToStored(recipe.BendMode),
            Material = recipe.Material,
            TotalLength = recipe.TotalLength,
            TubeDiameter = recipe.TubeDiameter,
            WallThickness = recipe.WallThickness,
            BendRadius = recipe.BendRadius,
            LegLength = recipe.LegLength,
            BendArcLength = recipe.BendArcLength,
            CompensationMeasurementSpan = recipe.CompensationMeasurementSpan,
            CompensationD1 = recipe.CompensationD1,
            CompensationD2 = recipe.CompensationD2,
            CompensationAngleDegrees = recipe.CompensationAngleDegrees,
            PushStrokeCompensation = recipe.PushStrokeCompensation,
            PushBendingCompensation = recipe.PushBendingCompensation,
            IsCompensationCalculated = recipe.IsCompensationCalculated,
            CompensationCalculatedAt = recipe.CompensationCalculatedAt,
            PayloadJson = JsonSerializer.Serialize(recipe, SerializerOptions),
            UpdatedAt = DateTime.Now
        };
    }

    /// <summary>把当前配方集合写入数据库。</summary>
    private void Persist()
    {
        try
        {
            _database.SaveRecipes(_recipes.Select(ToEntity));
        }
        catch (Exception)
        {
            // 数据库写入失败不影响软件运行。
        }
    }

    /// <summary>创建默认 U 型弯示例配方。</summary>
    /// <returns>默认配方。</returns>
    private static BendRecipe CreateDefaultRecipe()
    {
        var bendRadius = 60d;
        var arcLength = Math.PI * bendRadius;
        var legLength = (1200d - arcLength) / 2d;
        return new BendRecipe
        {
            Name = "U-bend Sample - Φ25 Tube",
            TubeDiameter = 25,
            WallThickness = 2,
            Material = "Q235",
            TotalLength = 1200,
            BendMode = "Push Bending",
            BendRadius = bendRadius,
            BendArcLength = arcLength,
            LegLength = legLength,
            CompensationBendRadius = bendRadius,
            Steps = new List<BendProcessStep>
            {
                new()
                {
                    StepNo = 1,
                    SegmentLength = legLength,
                    BendAngle = 180,
                    RotationAngle = 0,
                    ToolRadius = bendRadius,
                    Compensation = 0
                },
                new()
                {
                    StepNo = 2,
                    SegmentLength = legLength,
                    BendAngle = 0,
                    RotationAngle = 0,
                    ToolRadius = bendRadius,
                    Compensation = 0
                }
            }
        };
    }
}
