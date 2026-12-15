using System.Collections.ObjectModel;
using Prism.Mvvm;

namespace HangRuiBendApp.Infrastructure.Models;

public sealed class TubeProgram : BindableBase
{
    private TubePartParameters _parameters = new();
    private TubeCalibration _calibration = new();
    private ObservableCollection<BendPoint> _points = new();

    public TubePartParameters Parameters
    {
        get => _parameters;
        set => SetProperty(ref _parameters, value);
    }

    public TubeCalibration Calibration
    {
        get => _calibration;
        set => SetProperty(ref _calibration, value);
    }

    public ObservableCollection<BendPoint> Points
    {
        get => _points;
        set => SetProperty(ref _points, value);
    }
}
