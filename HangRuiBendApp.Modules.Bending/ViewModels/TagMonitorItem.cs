using HangRuiBendApp.Communication.Models;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 点位监视项：展示单个 PLC 点位的配置信息与最新读数。
/// </summary>
public sealed class TagMonitorItem : BindableBase
{
    /// <summary>最新原始值。</summary>
    private object? _rawValue;

    /// <summary>最新工程值。</summary>
    private double? _engineeringValue;

    /// <summary>最近一次读取的时间戳。</summary>
    private DateTime _timestamp;

    /// <summary>
    /// 根据点位描述创建监视项。
    /// </summary>
    /// <param name="tag">点位描述。</param>
    public TagMonitorItem(TagDescriptor tag)
    {
        Name = tag.Name;
        Address = tag.Address;
        DataType = tag.DataType.ToString();
        Access = tag.Access.ToString();
        Unit = tag.Unit;
        ScaleText = tag.Scale.ToString();
        OffsetText = tag.Offset.ToString();
        Description = tag.Description;
    }

    /// <summary>点位名称。</summary>
    public string Name { get; }

    /// <summary>PLC 地址。</summary>
    public string Address { get; }

    /// <summary>数据类型文字。</summary>
    public string DataType { get; }

    /// <summary>读写权限文字。</summary>
    public string Access { get; }

    /// <summary>单位文字。</summary>
    public string Unit { get; }

    /// <summary>比例系数文字。</summary>
    public string ScaleText { get; }

    /// <summary>偏移量文字。</summary>
    public string OffsetText { get; }

    /// <summary>点位说明。</summary>
    public string Description { get; }

    /// <summary>最新原始值。</summary>
    public object? RawValue
    {
        get => _rawValue;
        private set
        {
            if (SetProperty(ref _rawValue, value))
            {
                RaisePropertyChanged(nameof(RawValueText));
            }
        }
    }

    /// <summary>原始值的文字显示。</summary>
    public string RawValueText => RawValue?.ToString() ?? "--";

    /// <summary>最新工程值。</summary>
    public double? EngineeringValue
    {
        get => _engineeringValue;
        private set => SetProperty(ref _engineeringValue, value);
    }

    /// <summary>最近一次读取的时间戳。</summary>
    public DateTime Timestamp
    {
        get => _timestamp;
        private set => SetProperty(ref _timestamp, value);
    }

    /// <summary>
    /// 用一次采集结果更新监视项。
    /// </summary>
    /// <param name="result">点位读取结果。</param>
    public void Update(PlcTagReadResult result)
    {
        RawValue = result.RawValue;
        EngineeringValue = result.EngineeringValue;
        Timestamp = result.Timestamp;
    }
}
