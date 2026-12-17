namespace HangRuiBendApp.Core.Services;

/// <summary>
/// 离线模拟服务：在未连接 PLC 时周期生成模拟点位，用于演练监控、报警、历史与趋势功能。
/// </summary>
public interface ISimulationService : IDisposable
{
    /// <summary>模拟是否正在运行。</summary>
    bool IsRunning { get; }

    /// <summary>当前模拟场景：正常运行 / 急停报警 / 系统故障 / 恢复正常。</summary>
    string Scenario { get; set; }

    /// <summary>可用模拟场景列表。</summary>
    IReadOnlyList<string> Scenarios { get; }

    /// <summary>模拟运行状态或场景变化时触发的事件。</summary>
    event EventHandler? StateChanged;

    /// <summary>启动模拟数据生成。</summary>
    void Start();

    /// <summary>停止模拟数据生成。</summary>
    void Stop();
}
