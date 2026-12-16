namespace HangRuiBendApp.Core.Models;

/// <summary>
/// 折弯配方：描述一次加工任务的管料规格、材质、总长以及工步列表。
/// </summary>
public sealed class BendRecipe : ObservableObject
{
    /// <summary>配方唯一标识，创建时自动生成。</summary>
    private string _id = Guid.NewGuid().ToString("N");

    /// <summary>配方名称，用于在界面列表中区分不同任务。</summary>
    private string _name = string.Empty;

    /// <summary>管料外径（mm）。</summary>
    private double _tubeDiameter;

    /// <summary>管料壁厚（mm）。</summary>
    private double _wallThickness;

    /// <summary>管料材质牌号，例如 Q235。</summary>
    private string _material = string.Empty;

    /// <summary>管料总长（mm）。</summary>
    private double _totalLength;

    /// <summary>该配方包含的折弯工步集合。</summary>
    private List<BendProcessStep> _steps = new();

    /// <summary>配方唯一标识。</summary>
    public string Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    /// <summary>配方名称。</summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>管料外径（mm）。</summary>
    public double TubeDiameter
    {
        get => _tubeDiameter;
        set => SetProperty(ref _tubeDiameter, value);
    }

    /// <summary>管料壁厚（mm）。</summary>
    public double WallThickness
    {
        get => _wallThickness;
        set => SetProperty(ref _wallThickness, value);
    }

    /// <summary>管料材质牌号。</summary>
    public string Material
    {
        get => _material;
        set => SetProperty(ref _material, value);
    }

    /// <summary>管料总长（mm）。</summary>
    public double TotalLength
    {
        get => _totalLength;
        set => SetProperty(ref _totalLength, value);
    }

    /// <summary>该配方包含的折弯工步集合。</summary>
    public List<BendProcessStep> Steps
    {
        get => _steps;
        set => SetProperty(ref _steps, value);
    }

    /// <summary>
    /// 创建配方的深拷贝（含各工步副本），用于编辑配方时先复制再修改。
    /// </summary>
    /// <returns>包含相同参数的新配方实例。</returns>
    public BendRecipe Clone()
    {
        return new BendRecipe
        {
            Id = Id,
            Name = Name,
            TubeDiameter = TubeDiameter,
            WallThickness = WallThickness,
            Material = Material,
            TotalLength = TotalLength,
            Steps = Steps.Select(step => step.Clone()).ToList()
        };
    }
}
