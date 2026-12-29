using System.Text.Json;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 基于 JSON 文件的配方服务：负责配方的加载、持久化，并内置示例配方与旧示例迁移逻辑。
/// </summary>
public sealed class JsonRecipeService : IRecipeService
{
    /// <summary>JSON 序列化配置：缩进输出且忽略大小写。</summary>
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>配方文件的存放路径。</summary>
    private readonly string _filePath;

    /// <summary>内存中缓存的配方集合。</summary>
    private readonly List<BendRecipe> _recipes = new();

    /// <summary>
    /// 创建服务并立即加载配方文件。
    /// </summary>
    /// <param name="filePath">配方文件路径。</param>
    public JsonRecipeService(string filePath)
    {
        _filePath = filePath;
        Reload();
    }

    /// <summary>当前已加载的配方集合。</summary>
    public IReadOnlyList<BendRecipe> Recipes => _recipes;

    /// <summary>配方集合发生变化时触发的事件。</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// 重新加载配方文件；文件缺失或损坏时回退到默认示例配方。
    /// </summary>
    public void Reload()
    {
        _recipes.Clear();

        try
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                var loaded = JsonSerializer.Deserialize<List<BendRecipe>>(json, SerializerOptions);
                if (loaded is not null)
                {
                    _recipes.AddRange(loaded.Where(item => item is not null));
                }
            }
        }
        catch (Exception)
        {
            // 配方文件损坏时回退到默认配方，避免影响软件启动。
            _recipes.Clear();
        }

        foreach (var recipe in _recipes.Where(recipe => string.IsNullOrWhiteSpace(recipe.Id)))
        {
            recipe.Id = Guid.NewGuid().ToString("N");
        }

        if (_recipes.Count == 0)
        {
            _recipes.Add(CreateDefaultRecipe());
            Persist();
        }
        else if (TryMigrateLegacySample())
        {
            Persist();
        }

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

    /// <summary>
    /// 新增或更新一个配方（按 Id 判断是新增还是覆盖）并立即写盘。
    /// </summary>
    /// <param name="recipe">要保存的配方。</param>
    public void AddOrUpdate(BendRecipe recipe)
    {
        if (IsNameExists(recipe.Name, recipe.Id))
        {
            throw new InvalidOperationException("Recipe name already exists. Please change it before saving.");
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

    /// <summary>
    /// 按 Id 删除配方并立即写盘。
    /// </summary>
    /// <param name="id">配方唯一标识。</param>
    public void Delete(string id)
    {
        _recipes.RemoveAll(item => item.Id == id);
        Persist();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>把内存中的配方集合写回 JSON 文件。</summary>
    private void Persist()
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_filePath, JsonSerializer.Serialize(_recipes, SerializerOptions));
    }

    /// <summary>
    /// 创建内置示例配方：1200 mm 直管对折成 180° 的 U 型弯。
    /// </summary>
    /// <returns>新的示例配方实例。</returns>
    private static BendRecipe CreateDefaultRecipe()
    {
        return new BendRecipe
        {
            Name = "U-bend Sample - Φ25 Tube",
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

    /// <summary>
    /// 把旧版示例配方（45°/90°/45° 空间折弯或旧参数 U 型弯）迁移为当前的 U 型弯示例。
    /// </summary>
    /// <returns>发生迁移返回 true，否则返回 false。</returns>
    private bool TryMigrateLegacySample()
    {
        var legacy = _recipes.FirstOrDefault(recipe =>
            (recipe.Name == "Sample Recipe - Φ25 Tube" || recipe.Name == "U-bend Sample - Φ25 Tube")
            && !IsUshapedSample(recipe));

        if (legacy is null)
        {
            return false;
        }

        var replacement = CreateDefaultRecipe();
        replacement.Id = legacy.Id;
        var index = _recipes.IndexOf(legacy);
        _recipes[index] = replacement;
        return true;
    }

    /// <summary>
    /// 判断配方是否为当前版本的 U 型弯示例（两工步：600 mm 直管 + 180° 回弯 + 600 mm 直管）。
    /// </summary>
    /// <param name="recipe">待判断的配方。</param>
    /// <returns>符合示例特征返回 true。</returns>
    private static bool IsUshapedSample(BendRecipe recipe)
    {
        return recipe.Steps.Count == 2
            && Math.Abs(recipe.Steps[0].BendAngle - 180) < 0.01
            && Math.Abs(recipe.Steps[1].BendAngle) < 0.01
            && Math.Abs(recipe.TotalLength - 1200) < 0.01
            && Math.Abs(recipe.Steps[0].SegmentLength - 600) < 0.01;
    }
}
