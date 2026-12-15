using HangRuiBendApp.Infrastructure.Models;
using Prism.Events;

namespace HangRuiBendApp.Infrastructure.Events;

public sealed class DeviceStatusChangedEvent : PubSubEvent<DeviceStatus>
{
}
