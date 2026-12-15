using Prism.Mvvm;

namespace HangRuiBendApp.Infrastructure.Models;

public sealed class BendPoint : BindableBase
{
    private string _name = string.Empty;
    private double _theoreticalX;
    private double _theoreticalY;
    private double _theoreticalA;
    private double _compensationX;
    private double _compensationY;
    private double _compensationA;
    private double _coefficientO = 0.333;
    private double _coefficientQ = 0.333;
    private double _coefficientM = 0.333;
    private double _coefficientP = 0.667;
    private double _coefficientR = 0.667;
    private double _coefficientN = 0.667;
    private bool _isActive;

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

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

    public double CoefficientO
    {
        get => _coefficientO;
        set => SetProperty(ref _coefficientO, value);
    }

    public double CoefficientQ
    {
        get => _coefficientQ;
        set => SetProperty(ref _coefficientQ, value);
    }

    public double CoefficientM
    {
        get => _coefficientM;
        set => SetProperty(ref _coefficientM, value);
    }

    public double CoefficientP
    {
        get => _coefficientP;
        set => SetProperty(ref _coefficientP, value);
    }

    public double CoefficientR
    {
        get => _coefficientR;
        set => SetProperty(ref _coefficientR, value);
    }

    public double CoefficientN
    {
        get => _coefficientN;
        set => SetProperty(ref _coefficientN, value);
    }

    public bool IsActive
    {
        get => _isActive;
        set => SetProperty(ref _isActive, value);
    }

    public double FinalX => TheoreticalX + CompensationX;

    public double FinalY => TheoreticalY + CompensationY;

    public double FinalA => TheoreticalA + CompensationA;
}
