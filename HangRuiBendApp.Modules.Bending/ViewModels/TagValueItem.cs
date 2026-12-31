using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 点位实时值显示项，供通信诊断页的轴状态与分系统监控页签绑定。
/// </summary>
public sealed class TagValueItem : BindableBase
{
    /// <summary>点位名称。</summary>
    private string _name = string.Empty;

    /// <summary>点位注释/说明。</summary>
    private string _description = string.Empty;

    /// <summary>点位地址。</summary>
    private string _address = string.Empty;

    /// <summary>点位分组。</summary>
    private string _group = string.Empty;

    /// <summary>数据类型文字。</summary>
    private string _dataType = string.Empty;

    /// <summary>访问权限文字。</summary>
    private string _access = string.Empty;

    /// <summary>单位。</summary>
    private string _unit = string.Empty;

    /// <summary>实时值文字。</summary>
    private string _value = "--";

    /// <summary>最近更新时间。</summary>
    private DateTime _updatedAt;

    /// <summary>本轮采集是否发生变化。</summary>
    private bool _isChanged;

    /// <summary>点位名称。</summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>点位注释/说明。</summary>
    public string Description
    {
        get => _description;
        set => SetProperty(ref _description, value);
    }

    /// <summary>点位地址。</summary>
    public string Address
    {
        get => _address;
        set => SetProperty(ref _address, value);
    }

    /// <summary>点位分组。</summary>
    public string Group
    {
        get => _group;
        set => SetProperty(ref _group, value);
    }

    /// <summary>数据类型文字。</summary>
    public string DataType
    {
        get => _dataType;
        set => SetProperty(ref _dataType, value);
    }

    /// <summary>访问权限文字。</summary>
    public string Access
    {
        get => _access;
        set => SetProperty(ref _access, value);
    }

    /// <summary>单位。</summary>
    public string Unit
    {
        get => _unit;
        set => SetProperty(ref _unit, value);
    }

    /// <summary>实时值文字。</summary>
    public string Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }

    /// <summary>最近更新时间。</summary>
    public DateTime UpdatedAt
    {
        get => _updatedAt;
        set => SetProperty(ref _updatedAt, value);
    }

    /// <summary>本轮采集是否发生变化。</summary>
    public bool IsChanged
    {
        get => _isChanged;
        set => SetProperty(ref _isChanged, value);
    }
}
