namespace HangRuiBendApp.Core.Models;

public sealed class BendRecipe : ObservableObject
{
    private string _id = Guid.NewGuid().ToString("N");
    private string _name = string.Empty;
    private double _tubeDiameter;
    private double _wallThickness;
    private string _material = string.Empty;
    private double _totalLength;
    private List<BendProcessStep> _steps = new();

    public string Id
    {
        get => _id;
        set => SetProperty(ref _id, value);
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public double TubeDiameter
    {
        get => _tubeDiameter;
        set => SetProperty(ref _tubeDiameter, value);
    }

    public double WallThickness
    {
        get => _wallThickness;
        set => SetProperty(ref _wallThickness, value);
    }

    public string Material
    {
        get => _material;
        set => SetProperty(ref _material, value);
    }

    public double TotalLength
    {
        get => _totalLength;
        set => SetProperty(ref _totalLength, value);
    }

    public List<BendProcessStep> Steps
    {
        get => _steps;
        set => SetProperty(ref _steps, value);
    }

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
