using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

public interface IMachineService
{
    MachineStatus GetStatus();

    void SetTargetAngle(double angle);
}
