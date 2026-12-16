using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 功能页指标项：一条“名称 - 数值”的只读展示数据。
/// </summary>
public sealed class FunctionMetric : BindableBase
{
    /// <summary>
    /// 创建指标项。
    /// </summary>
    /// <param name="label">指标名称。</param>
    /// <param name="value">指标数值（已格式化的文字）。</param>
    public FunctionMetric(string label, string value)
    {
        Label = label;
        Value = value;
    }

    /// <summary>指标名称。</summary>
    public string Label { get; }

    /// <summary>指标数值文字。</summary>
    public string Value { get; }
}
