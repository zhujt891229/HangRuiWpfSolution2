using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

public interface IRecipeService
{
    IReadOnlyList<BendRecipe> Recipes { get; }

    event EventHandler? Changed;

    void AddOrUpdate(BendRecipe recipe);

    void Delete(string id);

    void Reload();
}
