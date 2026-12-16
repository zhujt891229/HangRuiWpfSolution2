using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 功能页参数项：可调节的数值参数，附带名称、上限与单位。
/// </summary>
public sealed class FunctionParameter : BindableBase
{
    /// <summary>参数当前值。</summary>
    private double _value;

    /// <summary>
    /// 创建参数项。
    /// </summary>
    /// <param name="label">参数名称。</param>
    /// <param name="value">初始值。</param>
    /// <param name="maximum">允许的最大值。</param>
    /// <param name="unit">单位文字，可为空。</param>
    public FunctionParameter(string label, double value, double maximum, string unit)
    {
        Label = label;
        Maximum = maximum;
        Unit = unit;
        _value = value;
    }

    /// <summary>参数名称。</summary>
    public string Label { get; }

    /// <summary>允许的最大值。</summary>
    public double Maximum { get; }

    /// <summary>单位文字。</summary>
    public string Unit { get; }

    /// <summary>参数当前值。</summary>
    public double Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }
}
