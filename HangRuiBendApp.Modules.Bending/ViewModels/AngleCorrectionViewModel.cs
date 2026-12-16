using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 角度矫正 ViewModel：记录两次实测尺寸与由此计算出的角度矫正量。
/// </summary>
public sealed class AngleCorrectionViewModel : BindableBase
{
    /// <summary>第一次实测尺寸 D1。</summary>
    private double _d1 = 734.9;

    /// <summary>第二次实测尺寸 D2。</summary>
    private double _d2 = 734.9;

    /// <summary>两次测量之间的基准距离。</summary>
    private double _distanceBetween = 1000;

    /// <summary>计算得到的角度矫正量（度）。</summary>
    private double _angleCorrection;

    /// <summary>第一次实测尺寸 D1。</summary>
    public double D1
    {
        get => _d1;
        set => SetProperty(ref _d1, value);
    }

    /// <summary>第二次实测尺寸 D2。</summary>
    public double D2
    {
        get => _d2;
        set => SetProperty(ref _d2, value);
    }

    /// <summary>两次测量之间的基准距离。</summary>
    public double DistanceBetween
    {
        get => _distanceBetween;
        set => SetProperty(ref _distanceBetween, value);
    }

    /// <summary>计算得到的角度矫正量（度）。</summary>
    public double AngleCorrection
    {
        get => _angleCorrection;
        set => SetProperty(ref _angleCorrection, value);
    }
}
