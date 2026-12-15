using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

public sealed class MockTubeProgramService : ITubeProgramService
{
    private readonly TubeProgram _program = CreateProgram();

    public TubeProgram GetCurrentProgram()
    {
        return _program;
    }

    public void Save(TubeProgram program)
    {
    }

    private static TubeProgram CreateProgram()
    {
        var program = new TubeProgram();

        program.Points.Add(new BendPoint
        {
            Name = "点1理论",
            TheoreticalX = -380,
            TheoreticalY = 2100,
            TheoreticalA = 0,
            IsActive = true
        });
        program.Points.Add(new BendPoint
        {
            Name = "点2理论",
            TheoreticalX = -380,
            TheoreticalY = 2100,
            TheoreticalA = 0,
            IsActive = true
        });
        program.Points.Add(new BendPoint
        {
            Name = "点3理论",
            TheoreticalX = 138.6,
            TheoreticalY = 2229.4,
            TheoreticalA = 13.7,
            CompensationA = 2,
            IsActive = true
        });
        program.Points.Add(new BendPoint
        {
            Name = "点4理论",
            TheoreticalX = 2519.3,
            TheoreticalY = 799.3,
            TheoreticalA = 90,
            IsActive = true
        });
        program.Points.Add(new BendPoint
        {
            Name = "点5理论",
            TheoreticalX = 1218.5,
            TheoreticalY = -2100,
            TheoreticalA = 180,
            IsActive = false
        });

        return program;
    }
}
