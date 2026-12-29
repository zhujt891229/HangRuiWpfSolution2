using HangRuiBendApp.Infrastructure.Events;
using HangRuiBendApp.Infrastructure.Models;
using Prism.Events;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 模拟设备状态服务：维护一份内存状态并通过 Prism 事件总线广播变化。
/// </summary>
public sealed class MockDeviceStatusService : IDeviceStatusService
{
    /// <summary>Prism 事件总线，用于广播设备状态变化。</summary>
    private readonly IEventAggregator _eventAggregator;

    /// <summary>当前的设备状态。</summary>
    private DeviceStatus _current = new()
    {
        State = DeviceRunState.Disconnected,
        Message = "Please check the PLC connection or communication settings."
    };

    /// <summary>
    /// 创建模拟设备状态服务。
    /// </summary>
    /// <param name="eventAggregator">Prism 事件总线。</param>
    public MockDeviceStatusService(IEventAggregator eventAggregator)
    {
        _eventAggregator = eventAggregator;
    }

    /// <summary>获取当前的设备状态。</summary>
    /// <returns>当前设备状态快照。</returns>
    public DeviceStatus GetCurrent()
    {
        return _current;
    }

    /// <summary>
    /// 设置为未连接状态。
    /// </summary>
    /// <param name="message">提示文字。</param>
    public void SetDisconnected(string message = "Please check the PLC connection or communication settings.")
    {
        Publish(new DeviceStatus
        {
            State = DeviceRunState.Disconnected,
            Message = message
        });
    }

    /// <summary>
    /// 设置为运行状态。
    /// </summary>
    /// <param name="operationStep">当前作业步骤说明。</param>
    public void SetRunning(string operationStep)
    {
        Publish(new DeviceStatus
        {
            State = DeviceRunState.Running,
            OperationStep = operationStep
        });
    }

    /// <summary>
    /// 设置为故障状态。
    /// </summary>
    /// <param name="faultReason">故障原因说明。</param>
    public void SetFault(string faultReason)
    {
        Publish(new DeviceStatus
        {
            State = DeviceRunState.Fault,
            FaultReason = faultReason
        });
    }

    /// <summary>
    /// 更新当前状态并广播事件。
    /// </summary>
    /// <param name="status">新的设备状态。</param>
    private void Publish(DeviceStatus status)
    {
        _current = status;
        _eventAggregator.GetEvent<DeviceStatusChangedEvent>().Publish(status);
    }
}
