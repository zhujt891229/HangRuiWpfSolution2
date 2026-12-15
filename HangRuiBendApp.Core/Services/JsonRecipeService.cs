using System.Text.Json;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

public sealed class JsonRecipeService : IRecipeService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;
    private readonly List<BendRecipe> _recipes = new();

    public JsonRecipeService(string filePath)
    {
        _filePath = filePath;
        Reload();
    }

    public IReadOnlyList<BendRecipe> Recipes => _recipes;

    public event EventHandler? Changed;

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

    public void Delete(string id)
    {
        _recipes.RemoveAll(item => item.Id == id);
        Persist();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Persist()
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_filePath, JsonSerializer.Serialize(_recipes, SerializerOptions));
    }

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

    private bool TryMigrateLegacySample()
    {
        var legacy = _recipes.FirstOrDefault(recipe =>
            (recipe.Name == "示例配方-Φ25圆管" || recipe.Name == "U型弯示例-Φ25圆管")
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

    private static bool IsUshapedSample(BendRecipe recipe)
    {
        return recipe.Steps.Count == 2
            && Math.Abs(recipe.Steps[0].BendAngle - 180) < 0.01
            && Math.Abs(recipe.Steps[1].BendAngle) < 0.01
            && Math.Abs(recipe.TotalLength - 1200) < 0.01
            && Math.Abs(recipe.Steps[0].SegmentLength - 600) < 0.01;
    }
}
