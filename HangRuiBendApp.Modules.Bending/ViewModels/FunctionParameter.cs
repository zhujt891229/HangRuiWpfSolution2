using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

public sealed class FunctionParameter : BindableBase
{
    private double _value;

    public FunctionParameter(string label, double value, double maximum, string unit)
    {
        Label = label;
        Maximum = maximum;
        Unit = unit;
        _value = value;
    }

    public string Label { get; }

    public double Maximum { get; }

    public string Unit { get; }

    public double Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }
}
