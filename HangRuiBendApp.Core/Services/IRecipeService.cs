using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 配方服务：管理折弯配方的加载、保存、增删改。
/// </summary>
public interface IRecipeService
{
    /// <summary>当前已加载的配方集合。</summary>
    IReadOnlyList<BendRecipe> Recipes { get; }

    /// <summary>配方集合发生变化时触发的事件。</summary>
    event EventHandler? Changed;

    /// <summary>
    /// 新增或更新一个配方（按 Id 判断是新增还是覆盖）。
    /// 名称重复时抛出 InvalidOperationException。
    /// </summary>
    /// <param name="recipe">要保存的配方。</param>
    void AddOrUpdate(BendRecipe recipe);

    /// <summary>判断配方名称是否已存在。</summary>
    /// <param name="name">配方名称。</param>
    /// <param name="excludeId">需要排除的配方 Id，编辑时传入自身 Id。</param>
    /// <returns>已存在返回 true。</returns>
    bool IsNameExists(string name, string? excludeId = null);

    /// <summary>
    /// 按 Id 删除配方。
    /// </summary>
    /// <param name="id">配方唯一标识。</param>
    void Delete(string id);

    /// <summary>重新从持久化存储加载配方。</summary>
    void Reload();
}
