using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

public interface IDeviceStatusService
{
    DeviceStatus GetCurrent();

    void SetDisconnected(string message = "请检查 PLC 连接或通信设置。");

    void SetRunning(string operationStep);

    void SetFault(string faultReason);
}
