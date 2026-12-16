using System.Collections.ObjectModel;
using Prism.Mvvm;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 管件加工程序：由工艺参数、标定参数与折弯点集合组成完整的加工程序文件模型。
/// </summary>
public sealed class TubeProgram : BindableBase
{
    /// <summary>工艺参数。</summary>
    private TubePartParameters _parameters = new();

    /// <summary>标定参数。</summary>
    private TubeCalibration _calibration = new();

    /// <summary>折弯点集合。</summary>
    private ObservableCollection<BendPoint> _points = new();

    /// <summary>工艺参数。</summary>
    public TubePartParameters Parameters
    {
        get => _parameters;
        set => SetProperty(ref _parameters, value);
    }

    /// <summary>标定参数。</summary>
    public TubeCalibration Calibration
    {
        get => _calibration;
        set => SetProperty(ref _calibration, value);
    }

    /// <summary>折弯点集合。</summary>
    public ObservableCollection<BendPoint> Points
    {
        get => _points;
        set => SetProperty(ref _points, value);
    }
}
