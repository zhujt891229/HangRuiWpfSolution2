using HangRuiBendApp.Infrastructure.Models;
using Prism.Events;

namespace HangRuiBendApp.Infrastructure.Events;

/// <summary>
/// 设备状态变化事件：在设备运行状态、故障原因等发生变化时通过 Prism 事件总线广播。
/// </summary>
public sealed class DeviceStatusChangedEvent : PubSubEvent<DeviceStatus>
{
}
