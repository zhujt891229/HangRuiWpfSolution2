using System.Windows;
using System.Windows.Media;
using HangRuiBendApp.Communication.Services;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 历史趋势 ViewModel：从历史服务查询点位数据，并转换为可绑定的折线点集合。
/// </summary>
public sealed class TrendViewerViewModel : BindableBase
{
    private readonly IHistoryService _historyService;
    private readonly ITagLibraryService _tagLibrary;
    private string? _selectedTagName;
    private PointCollection _points = new();

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="historyService">历史数据服务。</param>
    /// <param name="tagLibrary">点位资产库服务。</param>
    public TrendViewerViewModel(IHistoryService historyService, ITagLibraryService tagLibrary)
    {
        _historyService = historyService;
        _tagLibrary = tagLibrary;

        TagNames = new List<string>(
            tagLibrary.Tags
                .Where(tag => tag.DataType is Communication.Models.TagDataType.Real
                    or Communication.Models.TagDataType.LReal
                    or Communication.Models.TagDataType.Int
                    or Communication.Models.TagDataType.DInt)
                .Select(tag => tag.Name)
                .OrderBy(name => name));

        From = DateTime.Now.AddHours(-1);
        To = DateTime.Now;
        SelectedTagName = TagNames.FirstOrDefault();
        QueryCommand = new DelegateCommand(Query);
    }

    /// <summary>可选数值点位名称。</summary>
    public IReadOnlyList<string> TagNames { get; }

    /// <summary>当前选择点位。</summary>
    public string? SelectedTagName
    {
        get => _selectedTagName;
        set => SetProperty(ref _selectedTagName, value);
    }

    /// <summary>查询起始时间。</summary>
    public DateTime From { get; set; }

    /// <summary>查询结束时间。</summary>
    public DateTime To { get; set; }

    /// <summary>趋势折线点集合。</summary>
    public PointCollection Points
    {
        get => _points;
        private set => SetProperty(ref _points, value);
    }

    /// <summary>状态提示。</summary>
    public string StatusMessage { get; private set; } = "Please select a point and query history data.";

    /// <summary>查询命令。</summary>
    public DelegateCommand QueryCommand { get; }

    /// <summary>查询历史数据并重建折线。</summary>
    private void Query()
    {
        if (string.IsNullOrWhiteSpace(SelectedTagName))
        {
            StatusMessage = "Please select a point first.";
            RaisePropertyChanged(nameof(StatusMessage));
            return;
        }

        var data = _historyService.Query(SelectedTagName, From, To, 1000);
        if (data.Count == 0)
        {
            Points = new PointCollection();
            StatusMessage = $"{SelectedTagName} has no historical data in the selected time range.";
            RaisePropertyChanged(nameof(StatusMessage));
            return;
        }

        var min = data.Min(point => point.Value);
        var max = data.Max(point => point.Value);
        var range = Math.Max(1e-6, max - min);
        var timeSpan = Math.Max(1.0, (To - From).TotalSeconds);

        var points = new PointCollection();
        foreach (var point in data)
        {
            var x = (point.Timestamp - From).TotalSeconds / timeSpan * 900.0;
            var y = 300.0 - (point.Value - min) / range * 280.0 - 10.0;
            points.Add(new Point(x, y));
        }

        Points = points;
        StatusMessage = $"{SelectedTagName}: {data.Count} points, min {min:F3}, max {max:F3}.";
        RaisePropertyChanged(nameof(StatusMessage));
    }
}
