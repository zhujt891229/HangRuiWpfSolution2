using Prism.Mvvm;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 一个折弯点：保存理论值、补偿值与最终下发值，以及一组用于回弹计算的系数。
/// 理论值或补偿值变化时会自动刷新对应的最终值。
/// </summary>
public sealed class BendPoint : BindableBase
{
    /// <summary>折弯点名称。</summary>
    private string _name = string.Empty;

    /// <summary>X 方向理论值。</summary>
    private double _theoreticalX;

    /// <summary>Y 方向理论值。</summary>
    private double _theoreticalY;

    /// <summary>角度理论值（度）。</summary>
    private double _theoreticalA;

    /// <summary>X 方向补偿值。</summary>
    private double _compensationX;

    /// <summary>Y 方向补偿值。</summary>
    private double _compensationY;

    /// <summary>角度补偿值（度）。</summary>
    private double _compensationA;

    /// <summary>回弹系数 O。</summary>
    private double _coefficientO = 0.333;

    /// <summary>回弹系数 Q。</summary>
    private double _coefficientQ = 0.333;

    /// <summary>回弹系数 M。</summary>
    private double _coefficientM = 0.333;

    /// <summary>回弹系数 P。</summary>
    private double _coefficientP = 0.667;

    /// <summary>回弹系数 R。</summary>
    private double _coefficientR = 0.667;

    /// <summary>回弹系数 N。</summary>
    private double _coefficientN = 0.667;

    /// <summary>该折弯点是否参与本次加工。</summary>
    private bool _isActive;

    /// <summary>折弯点名称。</summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>X 方向理论值。</summary>
    public double TheoreticalX
    {
        get => _theoreticalX;
        set
        {
            if (SetProperty(ref _theoreticalX, value))
            {
                RaisePropertyChanged(nameof(FinalX));
            }
        }
    }

    /// <summary>Y 方向理论值。</summary>
    public double TheoreticalY
    {
        get => _theoreticalY;
        set
        {
            if (SetProperty(ref _theoreticalY, value))
            {
                RaisePropertyChanged(nameof(FinalY));
            }
        }
    }

    /// <summary>角度理论值（度）。</summary>
    public double TheoreticalA
    {
        get => _theoreticalA;
        set
        {
            if (SetProperty(ref _theoreticalA, value))
            {
                RaisePropertyChanged(nameof(FinalA));
            }
        }
    }

    /// <summary>X 方向补偿值。</summary>
    public double CompensationX
    {
        get => _compensationX;
        set
        {
            if (SetProperty(ref _compensationX, value))
            {
                RaisePropertyChanged(nameof(FinalX));
            }
        }
    }

    /// <summary>Y 方向补偿值。</summary>
    public double CompensationY
    {
        get => _compensationY;
        set
        {
            if (SetProperty(ref _compensationY, value))
            {
                RaisePropertyChanged(nameof(FinalY));
            }
        }
    }

    /// <summary>角度补偿值（度）。</summary>
    public double CompensationA
    {
        get => _compensationA;
        set
        {
            if (SetProperty(ref _compensationA, value))
            {
                RaisePropertyChanged(nameof(FinalA));
            }
        }
    }

    /// <summary>回弹系数 O。</summary>
    public double CoefficientO
    {
        get => _coefficientO;
        set => SetProperty(ref _coefficientO, value);
    }

    /// <summary>回弹系数 Q。</summary>
    public double CoefficientQ
    {
        get => _coefficientQ;
        set => SetProperty(ref _coefficientQ, value);
    }

    /// <summary>回弹系数 M。</summary>
    public double CoefficientM
    {
        get => _coefficientM;
        set => SetProperty(ref _coefficientM, value);
    }

    /// <summary>回弹系数 P。</summary>
    public double CoefficientP
    {
        get => _coefficientP;
        set => SetProperty(ref _coefficientP, value);
    }

    /// <summary>回弹系数 R。</summary>
    public double CoefficientR
    {
        get => _coefficientR;
        set => SetProperty(ref _coefficientR, value);
    }

    /// <summary>回弹系数 N。</summary>
    public double CoefficientN
    {
        get => _coefficientN;
        set => SetProperty(ref _coefficientN, value);
    }

    /// <summary>该折弯点是否参与本次加工。</summary>
    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    /// <summary>最终下发的 X 坐标 = 理论值 + 补偿值。</summary>
    public double FinalX => TheoreticalX + CompensationX;

    /// <summary>最终下发的 Y 坐标 = 理论值 + 补偿值。</summary>
    public double FinalY => TheoreticalY + CompensationY;

    /// <summary>最终下发的角度 = 理论值 + 补偿值。</summary>
    public double FinalA => TheoreticalA + CompensationA;
}
