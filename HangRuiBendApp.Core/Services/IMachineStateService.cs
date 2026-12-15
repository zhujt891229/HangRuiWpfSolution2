using HangRuiBendApp.Communication.Models;
using HangRuiBendApp.Core.Models;

namespace HangRuiBendApp.Core.Services;

public interface IMachineStateService
{
    MachineStateSnapshot Current { get; }

    event EventHandler<MachineStateSnapshot>? StateChanged;

    void SetConnected(string message = "PLC 已连接，等待采集数据。");

    void SetDisconnected(string message = "请检查 PLC 连接或通信设置。");

    void UpdateFromTags(IReadOnlyList<PlcTagReadResult> readings);
}
