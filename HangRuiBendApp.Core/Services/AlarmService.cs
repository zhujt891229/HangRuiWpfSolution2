using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 报警服务实现：监听设备状态变化，在进入/离开故障状态时自动生成或清除报警记录。
/// </summary>
public sealed class AlarmService : IAlarmService
{
    /// <summary>设备状态服务，用于感知故障状态的变化。</summary>
    private readonly IMachineStateService _machineStateService;

    /// <summary>当前激活的报警集合。</summary>
    private readonly List<AlarmRecord> _active = new();

    /// <summary>历史报警集合，最新的记录排在最前面。</summary>
    private readonly List<AlarmRecord> _history = new();

    /// <summary>上一次处理时的设备状态，用于识别故障的“进入”与“离开”边沿。</summary>
    private MachineOperatingState _lastState = MachineOperatingState.Disconnected;

    /// <summary>
    /// 创建报警服务并订阅设备状态变化。
    /// </summary>
    /// <param name="machineStateService">设备状态服务。</param>
    public AlarmService(IMachineStateService machineStateService)
    {
        _machineStateService = machineStateService;
        _machineStateService.StateChanged += OnMachineStateChanged;
    }

    /// <summary>当前仍处于激活状态的报警集合。</summary>
    public IReadOnlyList<AlarmRecord> ActiveAlarms => _active;

    /// <summary>历史报警集合（最新在前）。</summary>
    public IReadOnlyList<AlarmRecord> History => _history;

    /// <summary>报警集合发生变化时触发的事件。</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// 确认指定报警，表示操作员已知悉该报警。
    /// </summary>
    /// <param name="id">报警记录的唯一标识。</param>
    public void Acknowledge(Guid id)
    {
        var alarm = _active.FirstOrDefault(item => item.Id == id);
        if (alarm is not null && alarm.AcknowledgedAt is null)
        {
            alarm.AcknowledgedAt = DateTime.Now;
            RaiseChanged();
        }
    }

    /// <summary>批量确认所有尚未确认的激活报警。</summary>
    public void AcknowledgeAllActive()
    {
        foreach (var alarm in _active.Where(item => item.AcknowledgedAt is null))
        {
            alarm.AcknowledgedAt = DateTime.Now;
        }

        RaiseChanged();
    }

    /// <summary>清除历史记录中已经不再激活的报警。</summary>
    public void ClearHistory()
    {
        _history.RemoveAll(item => !item.IsActive);
        RaiseChanged();
    }

    /// <summary>
    /// 设备状态变化回调：进入故障时新增报警，离开故障时把报警标记为已清除。
    /// </summary>
    /// <param name="sender">事件发送方。</param>
    /// <param name="snapshot">最新的设备状态快照。</param>
    private void OnMachineStateChanged(object? sender, MachineStateSnapshot snapshot)
    {
        if (snapshot.State == MachineOperatingState.Fault && _lastState != MachineOperatingState.Fault)
        {
            var code = string.IsNullOrWhiteSpace(snapshot.FaultCode)
                ? snapshot.EmergencyStop ? "E-STOP" : "FAULT"
                : snapshot.FaultCode;

            var alarm = new AlarmRecord
            {
                Code = code,
                Level = AlarmLevel.Fault,
                Message = string.IsNullOrWhiteSpace(snapshot.FaultReason)
                    ? snapshot.OperationStep
                    : snapshot.FaultReason
            };

            _active.Add(alarm);
            _history.Insert(0, alarm);
            RaiseChanged();
        }
        else if (snapshot.State != MachineOperatingState.Fault && _lastState == MachineOperatingState.Fault)
        {
            var now = DateTime.Now;
            foreach (var alarm in _active)
            {
                alarm.IsActive = false;
                alarm.ClearedAt = now;
            }

            _active.Clear();
            RaiseChanged();
        }

        _lastState = snapshot.State;
    }

    /// <summary>触发 <see cref="Changed"/> 事件，通知界面刷新报警列表。</summary>
    private void RaiseChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
