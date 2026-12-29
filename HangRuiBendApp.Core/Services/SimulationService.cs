using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 离线模拟服务实现：每秒生成一组关键工艺点位，写入设备状态与历史数据。
/// 故障场景会触发现有 AlarmService 产生报警，便于无 PLC 环境下演练完整链路。
/// </summary>
public sealed class SimulationService : ISimulationService
{
    /// <summary>正常运行场景。</summary>
    public const string ScenarioNormal = "Normal Operation";

    /// <summary>急停报警场景。</summary>
    public const string ScenarioEmergencyStop = "E-Stop Alarm";

    /// <summary>系统故障场景。</summary>
    public const string ScenarioSystemFault = "System Fault";

    /// <summary>恢复正常场景。</summary>
    public const string ScenarioRecovery = "Resume Normal";

    private readonly IMachineStateService _machineStateService;
    private readonly IProductionFlowService _productionFlowService;
    private readonly IHistoryService _historyService;
    private readonly IPlcService _plcService;

    /// <summary>模拟定时器。</summary>
    private System.Threading.Timer? _timer;

    /// <summary>同步锁，保护启停与场景切换。</summary>
    private readonly object _sync = new();

    /// <summary>模拟角度步进计数。</summary>
    private int _step;

    /// <summary>是否已释放。</summary>
    private bool _disposed;

    /// <summary>
    /// 创建离线模拟服务。
    /// </summary>
    /// <param name="machineStateService">设备状态服务。</param>
    /// <param name="historyService">历史数据服务。</param>
    /// <param name="plcService">PLC 通信服务，用于连接时自动停止模拟。</param>
    /// <param name="productionFlowService">工序状态服务。</param>
    public SimulationService(
        IMachineStateService machineStateService,
        IHistoryService historyService,
        IPlcService plcService,
        IProductionFlowService productionFlowService)
    {
        _machineStateService = machineStateService;
        _historyService = historyService;
        _plcService = plcService;
        _productionFlowService = productionFlowService;
    }

    /// <summary>模拟是否正在运行。</summary>
    public bool IsRunning => _timer is not null;

    /// <summary>当前模拟场景。</summary>
    public string Scenario { get; set; } = ScenarioNormal;

    /// <summary>可用模拟场景列表。</summary>
    public IReadOnlyList<string> Scenarios { get; } = new[]
    {
        ScenarioNormal, ScenarioEmergencyStop, ScenarioSystemFault, ScenarioRecovery
    };

    /// <summary>模拟运行状态或场景变化时触发的事件。</summary>
    public event EventHandler? StateChanged;

    /// <summary>启动模拟数据生成。</summary>
    public void Start()
    {
        ThrowIfDisposed();
        if (_plcService.IsConnected)
        {
            return;
        }

        lock (_sync)
        {
            if (_timer is not null)
            {
                return;
            }

            _timer = new System.Threading.Timer(OnTick, null, TimeSpan.Zero, TimeSpan.FromSeconds(1));
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>停止模拟数据生成。</summary>
    public void Stop()
    {
        System.Threading.Timer? timer;
        lock (_sync)
        {
            timer = _timer;
            _timer = null;
        }

        timer?.Dispose();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>释放模拟定时器。</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Stop();
        _disposed = true;
    }

    /// <summary>定时生成模拟点位并向设备状态与历史服务写入数据。</summary>
    /// <param name="state">定时器状态对象。</param>
    private void OnTick(object? state)
    {
        if (_disposed)
        {
            return;
        }

        if (_plcService.IsConnected)
        {
            Stop();
            return;
        }

        _step++;
        var scenario = Scenario;
        var timestamp = DateTime.Now;

        bool emergencyStop = scenario == ScenarioEmergencyStop;
        bool faultActive = scenario == ScenarioSystemFault;
        bool normal = scenario is ScenarioNormal or ScenarioRecovery;
        bool servoEnabled = normal;
        bool cycleEnabled = normal;
        var targetAngle = normal ? 90d : 0d;
        var currentAngle = normal ? 82d + (_step % 9) : 0d;
        var pressure = normal ? 10d + (_step % 5) : 0d;
        var y1 = normal ? 60d + (_step % 12) * 10d : 0d;
        var x = normal ? 260d + (_step % 6) * 15d : 0d;
        var faultCode = faultActive ? "6" : emergencyStop ? "E-STOP" : string.Empty;

        var readings = new List<PlcTagReadResult>
        {
            Number("Ram Stroke Y1", y1, "mm", timestamp),
            Number("X-axis Backgauge Position", x, "mm", timestamp),
            Number("System Pressure", pressure, "MPa", timestamp),
            Number("Current Bend Angle", currentAngle, "°", timestamp),
            Number("Target Bend Angle", targetAngle, "°", timestamp),
            Bool("Servo Enable", servoEnabled, timestamp),
            Bool("Cycle Enable", cycleEnabled, timestamp),
            Bool("E-Stop", emergencyStop, timestamp),
            Bool("System Fault", faultActive, timestamp),
            new PlcTagReadResult("Fault Code", faultCode, null, string.Empty, timestamp, "Simulation", true)
        };

        _machineStateService.UpdateFromTags(readings);
        _productionFlowService.UpdateFromTags(readings);

        var points = new List<HistoryDataPoint>
        {
            Point(timestamp, "Ram Stroke Y1", y1, "mm"),
            Point(timestamp, "X-axis Backgauge Position", x, "mm"),
            Point(timestamp, "System Pressure", pressure, "MPa"),
            Point(timestamp, "Current Bend Angle", currentAngle, "°"),
            Point(timestamp, "Target Bend Angle", targetAngle, "°")
        };
        _historyService.Append(points);
    }

    /// <summary>构建数值型模拟点位读数。</summary>
    private static PlcTagReadResult Number(string name, double value, string unit, DateTime timestamp)
    {
        return new PlcTagReadResult(name, value, value, unit, timestamp, "Simulation", true);
    }

    /// <summary>构建布尔型模拟点位读数。</summary>
    private static PlcTagReadResult Bool(string name, bool value, DateTime timestamp)
    {
        return new PlcTagReadResult(name, value, value ? 1d : 0d, string.Empty, timestamp, "Simulation", true);
    }

    /// <summary>构建历史采样点。</summary>
    private static HistoryDataPoint Point(DateTime timestamp, string name, double value, string unit)
    {
        return new HistoryDataPoint
        {
            Timestamp = timestamp,
            TagName = name,
            Group = "Simulation",
            Value = value,
            Unit = unit
        };
    }

    /// <summary>已释放时抛出异常。</summary>
    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(SimulationService));
        }
    }
}
