using HangRuiBendApp.Infrastructure.Events;
using HangRuiBendApp.Infrastructure.Models;
using Prism.Events;

namespace HangRuiBendApp.Infrastructure.Services;

public sealed class MockDeviceStatusService : IDeviceStatusService
{
    private readonly IEventAggregator _eventAggregator;
    private DeviceStatus _current = new()
    {
        State = DeviceRunState.Disconnected,
        Message = "请检查 PLC 连接或通信设置。"
    };

    public MockDeviceStatusService(IEventAggregator eventAggregator)
    {
        _eventAggregator = eventAggregator;
    }

    public DeviceStatus GetCurrent()
    {
        return _current;
    }

    public void SetDisconnected(string message = "请检查 PLC 连接或通信设置。")
    {
        Publish(new DeviceStatus
        {
            State = DeviceRunState.Disconnected,
            Message = message
        });
    }

    public void SetRunning(string operationStep)
    {
        Publish(new DeviceStatus
        {
            State = DeviceRunState.Running,
            OperationStep = operationStep
        });
    }

    public void SetFault(string faultReason)
    {
        Publish(new DeviceStatus
        {
            State = DeviceRunState.Fault,
            FaultReason = faultReason
        });
    }

    private void Publish(DeviceStatus status)
    {
        _current = status;
        _eventAggregator.GetEvent<DeviceStatusChangedEvent>().Publish(status);
    }
}
