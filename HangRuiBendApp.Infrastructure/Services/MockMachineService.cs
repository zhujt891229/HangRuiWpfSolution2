using HangRuiBendApp.Infrastructure.Events;
using HangRuiBendApp.Infrastructure.Models;
using Prism.Events;

namespace HangRuiBendApp.Infrastructure.Services;

public sealed class MockMachineService : IMachineService
{
    private readonly IEventAggregator _eventAggregator;
    private readonly IDeviceStatusService _deviceStatusService;
    private double _targetAngle = 90;

    public MockMachineService(IEventAggregator eventAggregator, IDeviceStatusService deviceStatusService)
    {
        _eventAggregator = eventAggregator;
        _deviceStatusService = deviceStatusService;
    }

    public MachineStatus GetStatus()
    {
        return new MachineStatus
        {
            State = "模拟待机",
            RamPosition = 0,
            TargetAngle = _targetAngle,
            Pressure = 0,
            Message = "当前为模拟数据，未连接实际设备。",
            UpdatedAt = DateTime.Now
        };
    }

    public void SetTargetAngle(double angle)
    {
        _targetAngle = Math.Clamp(angle, 0, 135);
        _eventAggregator.GetEvent<MachineStatusChangedEvent>().Publish(GetStatus());
        _deviceStatusService.SetRunning($"折弯进行中，目标角度：{_targetAngle:F1}°，等待滑块到位。");
    }
}
