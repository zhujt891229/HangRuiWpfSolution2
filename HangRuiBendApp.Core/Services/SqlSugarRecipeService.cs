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

        Persist();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void AddOrUpdate(BendRecipe recipe)
    {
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

            _recipes.AddRange(loaded);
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
            var recipe = JsonSerializer.Deserialize<BendRecipe>(entity.PayloadJson, SerializerOptions);
            if (recipe is null)
            {
                return null;
            }

            recipe.Id = entity.Id;
            recipe.Name = entity.Name;
            recipe.BendMode = entity.BendMode;
            return recipe;
        }
        catch (Exception)
        {
            return null;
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
            BendMode = recipe.BendMode,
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
        return new BendRecipe
        {
            Name = "U型弯示例-Φ25圆管",
            TubeDiameter = 25,
            WallThickness = 2,
            Material = "Q235",
            TotalLength = 1200,
            Steps = new List<BendProcessStep>
            {
                new()
                {
                    StepNo = 1,
                    SegmentLength = 600,
                    BendAngle = 180,
                    RotationAngle = 0,
                    ToolRadius = 60,
                    Compensation = 0.6
                },
                new()
                {
                    StepNo = 2,
                    SegmentLength = 600,
                    BendAngle = 0,
                    RotationAngle = 0,
                    ToolRadius = 60,
                    Compensation = 0
                }
            }
        };
    }
}
