using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

public sealed class AngleCorrectionViewModel : BindableBase
{
    private double _d1 = 734.9;
    private double _d2 = 734.9;
    private double _distanceBetween = 1000;
    private double _angleCorrection;

    public double D1
    {
        get => _d1;
        set => SetProperty(ref _d1, value);
    }

    public double D2
    {
        get => _d2;
        set => SetProperty(ref _d2, value);
    }

    public double DistanceBetween
    {
        get => _distanceBetween;
        set => SetProperty(ref _distanceBetween, value);
    }

    public double AngleCorrection
    {
        get => _angleCorrection;
        set => SetProperty(ref _angleCorrection, value);
    }
}
