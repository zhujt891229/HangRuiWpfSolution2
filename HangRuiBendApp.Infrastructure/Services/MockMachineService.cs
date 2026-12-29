using HangRuiBendApp.Infrastructure.Events;
using HangRuiBendApp.Infrastructure.Models;
using Prism.Events;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 模拟机床服务：在未连接真实设备时提供模拟的机床状态与目标角度设置。
/// </summary>
public sealed class MockMachineService : IMachineService
{
    /// <summary>Prism 事件总线，用于广播机床状态变化。</summary>
    private readonly IEventAggregator _eventAggregator;

    /// <summary>设备状态服务，用于同步顶部状态条。</summary>
    private readonly IDeviceStatusService _deviceStatusService;

    /// <summary>当前目标弯曲角度（度）。</summary>
    private double _targetAngle = 90;

    /// <summary>
    /// 创建模拟机床服务。
    /// </summary>
    /// <param name="eventAggregator">Prism 事件总线。</param>
    /// <param name="deviceStatusService">设备状态服务。</param>
    public MockMachineService(IEventAggregator eventAggregator, IDeviceStatusService deviceStatusService)
    {
        _eventAggregator = eventAggregator;
        _deviceStatusService = deviceStatusService;
    }

    /// <summary>
    /// 获取当前机床状态（模拟数据）。
    /// </summary>
    /// <returns>机床状态快照。</returns>
    public MachineStatus GetStatus()
    {
        return new MachineStatus
        {
            State = "Simulated Standby",
            RamPosition = 0,
            TargetAngle = _targetAngle,
            Pressure = 0,
            Message = "Currently showing simulated data; no device connected.",
            UpdatedAt = DateTime.Now
        };
    }

    /// <summary>
    /// 设置目标弯曲角度（限制在 0~135 度），并广播状态变化。
    /// </summary>
    /// <param name="angle">目标角度（度）。</param>
    public void SetTargetAngle(double angle)
    {
        _targetAngle = Math.Clamp(angle, 0, 135);
        _eventAggregator.GetEvent<MachineStatusChangedEvent>().Publish(GetStatus());
        _deviceStatusService.SetRunning($"Bending in progress, target angle: {_targetAngle:F1}°, waiting for ram to reach position.");
    }
}
