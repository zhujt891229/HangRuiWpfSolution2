using HangRuiBendApp.Communication.Models;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

public sealed class TagMonitorItem : BindableBase
{
    private object? _rawValue;
    private double? _engineeringValue;
    private DateTime _timestamp;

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

    public string Name { get; }

    public string Address { get; }

    public string DataType { get; }

    public string Access { get; }

    public string Unit { get; }

    public string ScaleText { get; }

    public string OffsetText { get; }

    public string Description { get; }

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

    public string RawValueText => RawValue?.ToString() ?? "--";

    public double? EngineeringValue
    {
        get => _engineeringValue;
        private set => SetProperty(ref _engineeringValue, value);
    }

    public DateTime Timestamp
    {
        get => _timestamp;
        private set => SetProperty(ref _timestamp, value);
    }

    public void Update(PlcTagReadResult result)
    {
        RawValue = result.RawValue;
        EngineeringValue = result.EngineeringValue;
        Timestamp = result.Timestamp;
    }
}
