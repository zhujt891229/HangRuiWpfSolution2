using HangRuiBendApp.Infrastructure.Models;
using Prism.Events;

namespace HangRuiBendApp.Infrastructure.Events;

/// <summary>
/// 机床状态变化事件：广播滑块位置、目标角度、压力等运行数据。
/// </summary>
public sealed class MachineStatusChangedEvent : PubSubEvent<MachineStatus>
{
}
