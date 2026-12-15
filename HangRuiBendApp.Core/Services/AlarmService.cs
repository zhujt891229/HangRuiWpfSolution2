using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

public sealed class AlarmService : IAlarmService
{
    private readonly IMachineStateService _machineStateService;
    private readonly List<AlarmRecord> _active = new();
    private readonly List<AlarmRecord> _history = new();
    private MachineOperatingState _lastState = MachineOperatingState.Disconnected;

    public AlarmService(IMachineStateService machineStateService)
    {
        _machineStateService = machineStateService;
        _machineStateService.StateChanged += OnMachineStateChanged;
    }

    public IReadOnlyList<AlarmRecord> ActiveAlarms => _active;

    public IReadOnlyList<AlarmRecord> History => _history;

    public event EventHandler? Changed;

    public void Acknowledge(Guid id)
    {
        var alarm = _active.FirstOrDefault(item => item.Id == id);
        if (alarm is not null && alarm.AcknowledgedAt is null)
        {
            alarm.AcknowledgedAt = DateTime.Now;
            RaiseChanged();
        }
    }

    public void AcknowledgeAllActive()
    {
        foreach (var alarm in _active.Where(item => item.AcknowledgedAt is null))
        {
            alarm.AcknowledgedAt = DateTime.Now;
        }

        RaiseChanged();
    }

    public void ClearHistory()
    {
        _history.RemoveAll(item => !item.IsActive);
        RaiseChanged();
    }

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

    private void RaiseChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
