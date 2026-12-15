using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

public interface ITubeProgramService
{
    TubeProgram GetCurrentProgram();

    void Save(TubeProgram program);
}
