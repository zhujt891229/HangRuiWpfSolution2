using Prism.Mvvm;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 管件标定参数：保存折弯回弹计算所需的实测值与回归系数。
/// </summary>
public sealed class TubeCalibration : BindableBase
{
    /// <summary>实测中心高（CLR）。</summary>
    private double _measuredClr = 417.75;

    /// <summary>Dsp 参数。</summary>
    private double _dsp;

    /// <summary>Dl 参数。</summary>
    private double _dl = 100;

    /// <summary>Dbl 参数。</summary>
    private double _dbl;

    /// <summary>回弹系数 DrCof1。</summary>
    private double _drCof1 = 3.259033528;

    /// <summary>回弹系数 DrCof2。</summary>
    private double _drCof2 = -0.796462;

    /// <summary>回弹量 Dr。</summary>
    private double _dr = 29.27;

    /// <summary>补偿回弹量 BehuDr。</summary>
    private double _behuDr = -2.75;

    /// <summary>最终 X 补偿量 DxFinal。</summary>
    private double _dxFinal = 26.52;

    /// <summary>AB 段 X 方向二次补偿量 Dx2Ab。</summary>
    private double _dx2Ab = 8.6;

    /// <summary>BC 段 X 方向二次补偿量 Dx2Bc。</summary>
    private double _dx2Bc = 17.7;

    /// <summary>实测中心高（CLR）。</summary>
    public double MeasuredClr
    {
        get => _measuredClr;
        set => SetProperty(ref _measuredClr, value);
    }

    /// <summary>Dsp 参数。</summary>
    public double Dsp
    {
        get => _dsp;
        set => SetProperty(ref _dsp, value);
    }

    /// <summary>Dl 参数。</summary>
    public double Dl
    {
        get => _dl;
        set => SetProperty(ref _dl, value);
    }

    /// <summary>Dbl 参数。</summary>
    public double Dbl
    {
        get => _dbl;
        set => SetProperty(ref _dbl, value);
    }

    /// <summary>回弹系数 DrCof1。</summary>
    public double DrCof1
    {
        get => _drCof1;
        set => SetProperty(ref _drCof1, value);
    }

    /// <summary>回弹系数 DrCof2。</summary>
    public double DrCof2
    {
        get => _drCof2;
        set => SetProperty(ref _drCof2, value);
    }

    /// <summary>回弹量 Dr。</summary>
    public double Dr
    {
        get => _dr;
        set => SetProperty(ref _dr, value);
    }

    /// <summary>补偿回弹量 BehuDr。</summary>
    public double BehuDr
    {
        get => _behuDr;
        set => SetProperty(ref _behuDr, value);
    }

    /// <summary>最终 X 补偿量 DxFinal。</summary>
    public double DxFinal
    {
        get => _dxFinal;
        set => SetProperty(ref _dxFinal, value);
    }

    /// <summary>AB 段 X 方向二次补偿量 Dx2Ab。</summary>
    public double Dx2Ab
    {
        get => _dx2Ab;
        set => SetProperty(ref _dx2Ab, value);
    }

    /// <summary>BC 段 X 方向二次补偿量 Dx2Bc。</summary>
    public double Dx2Bc
    {
        get => _dx2Bc;
        set => SetProperty(ref _dx2Bc, value);
    }
}
