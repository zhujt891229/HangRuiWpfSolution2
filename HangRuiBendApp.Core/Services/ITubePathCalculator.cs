using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

public interface ITubePathCalculator
{
    TubePathResult Calculate(BendRecipe recipe, double progress = 1.0);
}
