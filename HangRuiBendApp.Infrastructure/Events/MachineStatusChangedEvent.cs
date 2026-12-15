using HangRuiBendApp.Infrastructure.Models;
using Prism.Events;

namespace HangRuiBendApp.Infrastructure.Events;

public sealed class MachineStatusChangedEvent : PubSubEvent<MachineStatus>
{
}
