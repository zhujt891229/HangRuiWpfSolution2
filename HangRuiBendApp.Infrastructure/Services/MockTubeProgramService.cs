using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 模拟管件加工程序服务：提供一份内置的示例程序，保存操作不做实际持久化。
/// </summary>
public sealed class MockTubeProgramService : ITubeProgramService
{
    /// <summary>内存中的示例加工程序。</summary>
    private readonly TubeProgram _program = CreateProgram();

    /// <summary>
    /// 获取当前加工程序。
    /// </summary>
    /// <returns>内置的示例加工程序。</returns>
    public TubeProgram GetCurrentProgram()
    {
        return _program;
    }

    /// <summary>
    /// 保存加工程序（模拟实现，不做持久化）。
    /// </summary>
    /// <param name="program">待保存的加工程序。</param>
    public void Save(TubeProgram program)
    {
    }

    /// <summary>
    /// 创建内置示例程序：包含 5 个折弯点及其理论值与补偿值。
    /// </summary>
    /// <returns>示例加工程序。</returns>
    private static TubeProgram CreateProgram()
    {
        var program = new TubeProgram();

        program.Points.Add(new BendPoint
        {
            Name = "Point 1 Theoretical",
            TheoreticalX = -380,
            TheoreticalY = 2100,
            TheoreticalA = 0,
            IsActive = true
        });
        program.Points.Add(new BendPoint
        {
            Name = "Point 2 Theoretical",
            TheoreticalX = -380,
            TheoreticalY = 2100,
            TheoreticalA = 0,
            IsActive = true
        });
        program.Points.Add(new BendPoint
        {
            Name = "Point 3 Theoretical",
            TheoreticalX = 138.6,
            TheoreticalY = 2229.4,
            TheoreticalA = 13.7,
            CompensationA = 2,
            IsActive = true
        });
        program.Points.Add(new BendPoint
        {
            Name = "Point 4 Theoretical",
            TheoreticalX = 2519.3,
            TheoreticalY = 799.3,
            TheoreticalA = 90,
            IsActive = true
        });
        program.Points.Add(new BendPoint
        {
            Name = "Point 5 Theoretical",
            TheoreticalX = 1218.5,
            TheoreticalY = -2100,
            TheoreticalA = 180,
            IsActive = false
        });

        return program;
    }
}
