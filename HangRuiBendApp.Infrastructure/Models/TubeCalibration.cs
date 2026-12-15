using Prism.Mvvm;

namespace HangRuiBendApp.Infrastructure.Models;

public sealed class TubeCalibration : BindableBase
{
    private double _measuredClr = 417.75;
    private double _dsp;
    private double _dl = 100;
    private double _dbl;
    private double _drCof1 = 3.259033528;
    private double _drCof2 = -0.796462;
    private double _dr = 29.27;
    private double _behuDr = -2.75;
    private double _dxFinal = 26.52;
    private double _dx2Ab = 8.6;
    private double _dx2Bc = 17.7;

    public double MeasuredClr
    {
        get => _measuredClr;
        set => SetProperty(ref _measuredClr, value);
    }

    public double Dsp
    {
        get => _dsp;
        set => SetProperty(ref _dsp, value);
    }

    public double Dl
    {
        get => _dl;
        set => SetProperty(ref _dl, value);
    }

    public double Dbl
    {
        get => _dbl;
        set => SetProperty(ref _dbl, value);
    }

    public double DrCof1
    {
        get => _drCof1;
        set => SetProperty(ref _drCof1, value);
    }

    public double DrCof2
    {
        get => _drCof2;
        set => SetProperty(ref _drCof2, value);
    }

    public double Dr
    {
        get => _dr;
        set => SetProperty(ref _dr, value);
    }

    public double BehuDr
    {
        get => _behuDr;
        set => SetProperty(ref _behuDr, value);
    }

    public double DxFinal
    {
        get => _dxFinal;
        set => SetProperty(ref _dxFinal, value);
    }

    public double Dx2Ab
    {
        get => _dx2Ab;
        set => SetProperty(ref _dx2Ab, value);
    }

    public double Dx2Bc
    {
        get => _dx2Bc;
        set => SetProperty(ref _dx2Bc, value);
    }
}
