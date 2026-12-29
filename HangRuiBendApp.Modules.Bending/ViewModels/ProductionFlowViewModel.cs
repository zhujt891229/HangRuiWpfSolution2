using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 生产流程监控 ViewModel：显示当前工序阶段、节拍、激活信号与阶段历史。
/// </summary>
public sealed class ProductionFlowViewModel : BindableBase, IDestructible
{
    /// <summary>工序状态服务。</summary>
    private readonly IProductionFlowService _productionFlowService;

    /// <summary>报表服务，用于导出阶段耗时 CSV。</summary>
    private readonly IReportService _reportService;

    /// <summary>节拍刷新定时器。</summary>
    private readonly DispatcherTimer _elapsedTimer;

    /// <summary>状态提示文字。</summary>
    private string _statusMessage = "Process status is driven by PLC feedback.";

    /// <summary>当前阶段名称。</summary>
    private string _stageName = "Unknown";

    /// <summary>当前阶段耗时文字。</summary>
    private string _stageElapsedText = "0 s";

    /// <summary>本件生产耗时文字。</summary>
    private string _cycleElapsedText = "0 s";

    /// <summary>激活信号文字。</summary>
    private string _activeSignalsText = "No active signal";

    /// <summary>
    /// 创建 ViewModel、初始化阶段列表并订阅工序状态变化。
    /// </summary>
    /// <param name="productionFlowService">工序状态服务。</param>
    /// <param name="reportService">报表服务。</param>
    public ProductionFlowViewModel(
        IProductionFlowService productionFlowService,
        IReportService reportService)
    {
        _productionFlowService = productionFlowService;
        _reportService = reportService;

        FlowStages = new ObservableCollection<ProductionStageItem>(
            ProductionStageExtensions.FlowSequence.Select(stage => new ProductionStageItem(stage)));
        HistoryItems = new ObservableCollection<ProductionStageHistoryItem>();

        ResetCommand = new DelegateCommand(ResetState);
        ExportStageReportCommand = new DelegateCommand(ExportStageReport);

        _elapsedTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _elapsedTimer.Tick += OnElapsedTick;

        ApplySnapshot(_productionFlowService.Current);
        _productionFlowService.StateChanged += OnStateChanged;
        _elapsedTimer.Start();
    }

    /// <summary>完整工序阶段列表。</summary>
    public ObservableCollection<ProductionStageItem> FlowStages { get; }

    /// <summary>最近的阶段历史。</summary>
    public ObservableCollection<ProductionStageHistoryItem> HistoryItems { get; }

    /// <summary>状态提示文字。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>当前阶段名称。</summary>
    public string StageName
    {
        get => _stageName;
        private set => SetProperty(ref _stageName, value);
    }

    /// <summary>当前阶段耗时文字。</summary>
    public string StageElapsedText
    {
        get => _stageElapsedText;
        private set => SetProperty(ref _stageElapsedText, value);
    }

    /// <summary>本件生产耗时文字。</summary>
    public string CycleElapsedText
    {
        get => _cycleElapsedText;
        private set => SetProperty(ref _cycleElapsedText, value);
    }

    /// <summary>激活信号文字。</summary>
    public string ActiveSignalsText
    {
        get => _activeSignalsText;
        private set => SetProperty(ref _activeSignalsText, value);
    }

    /// <summary>完成数量。</summary>
    public int CompletedCount => _productionFlowService.Current.CompletedCount;

    /// <summary>重置本地工序状态的命令。</summary>
    public DelegateCommand ResetCommand { get; }

    /// <summary>导出阶段耗时报表的命令。</summary>
    public DelegateCommand ExportStageReportCommand { get; }

    /// <summary>页面销毁时解除订阅并停止定时器。</summary>
    public void Destroy()
    {
        _productionFlowService.StateChanged -= OnStateChanged;
        _elapsedTimer.Stop();
        _elapsedTimer.Tick -= OnElapsedTick;
    }

    /// <summary>工序状态变化回调。</summary>
    private void OnStateChanged(object? sender, ProductionCycleSnapshot snapshot)
    {
        if (Application.Current?.Dispatcher.CheckAccess() == true)
        {
            ApplySnapshot(snapshot);
            return;
        }

        Application.Current?.Dispatcher.Invoke(() => ApplySnapshot(snapshot));
    }

    /// <summary>定时器回调：只刷新耗时文字。</summary>
    private void OnElapsedTick(object? sender, EventArgs e)
    {
        var snapshot = _productionFlowService.Current;
        StageElapsedText = FormatDuration(snapshot.StageElapsed);
        CycleElapsedText = FormatDuration(snapshot.CycleElapsed);
    }

    /// <summary>重置本地状态。</summary>
    private void ResetState()
    {
        _productionFlowService.Reset();
    }

    /// <summary>导出当前阶段历史为 CSV 报表。</summary>
    private void ExportStageReport()
    {
        var records = _productionFlowService.Current.History;
        if (records.Count == 0)
        {
            StatusMessage = "No stage history available to export.";
            return;
        }

        try
        {
            var result = _reportService.ExportProductionStageReport(records);
            StatusMessage = $"Stage duration report exported: {result.RowCount} rows; file: {result.FilePath}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Stage duration report export failed: {ex.Message}";
        }
    }

    /// <summary>把工序快照应用到界面。</summary>
    private void ApplySnapshot(ProductionCycleSnapshot snapshot)
    {
        StageName = snapshot.StageName;
        StatusMessage = snapshot.StatusMessage;
        StageElapsedText = FormatDuration(snapshot.StageElapsed);
        CycleElapsedText = FormatDuration(snapshot.CycleElapsed);
        ActiveSignalsText = snapshot.ActiveSignals.Count == 0
            ? "No active signal"
            : string.Join("、", snapshot.ActiveSignals);
        RaisePropertyChanged(nameof(CompletedCount));

        var currentIndex = ProductionStageExtensions.FlowSequence
            .ToList()
            .IndexOf(snapshot.Stage);
        foreach (var item in FlowStages)
        {
            item.IsDone = snapshot.Stage == ProductionStage.Completed
                          || (currentIndex >= 0 && item.Index < currentIndex);
            item.IsCurrent = currentIndex >= 0 && item.Index == currentIndex;
        }

        HistoryItems.Clear();
        foreach (var record in snapshot.History.AsEnumerable().Reverse().Take(12))
        {
            HistoryItems.Add(new ProductionStageHistoryItem(record));
        }
    }

    /// <summary>把时间跨度格式化为界面文字。</summary>
    private static string FormatDuration(TimeSpan value)
    {
        return $"{Math.Max(0, Math.Round(value.TotalSeconds)):F0} s";
    }
}

/// <summary>
/// 工序阶段显示项。
/// </summary>
public sealed class ProductionStageItem : BindableBase
{
    private bool _isCurrent;
    private bool _isDone;

    /// <summary>
    /// 创建阶段显示项。
    /// </summary>
    /// <param name="stage">工序阶段。</param>
    public ProductionStageItem(ProductionStage stage)
    {
        Stage = stage;
        Index = ProductionStageExtensions.FlowSequence.ToList().IndexOf(stage);
    }

    /// <summary>工序阶段。</summary>
    public ProductionStage Stage { get; }

    /// <summary>阶段顺序索引。</summary>
    public int Index { get; }

    /// <summary>阶段名称。</summary>
    public string Name => Stage.ToDisplayName();

    /// <summary>是否为当前阶段。</summary>
    public bool IsCurrent
    {
        get => _isCurrent;
        set => SetProperty(ref _isCurrent, value);
    }

    /// <summary>是否已完成该阶段。</summary>
    public bool IsDone
    {
        get => _isDone;
        set => SetProperty(ref _isDone, value);
    }

    /// <summary>阶段状态文字。</summary>
    public string StateText => IsCurrent ? "Current" : IsDone ? "Done" : "Pending";
}

/// <summary>
/// 阶段历史显示项。
/// </summary>
public sealed class ProductionStageHistoryItem
{
    /// <summary>
    /// 创建阶段历史显示项。
    /// </summary>
    /// <param name="record">阶段记录。</param>
    public ProductionStageHistoryItem(ProductionStageRecord record)
    {
        StageName = record.StageName;
        StartedAt = record.StartedAt;
        EndedAt = record.EndedAt;
        DurationText = $"{Math.Max(0, Math.Round(record.Duration.TotalSeconds)):F0} s";
    }

    /// <summary>阶段名称。</summary>
    public string StageName { get; }

    /// <summary>进入阶段时间。</summary>
    public DateTime StartedAt { get; }

    /// <summary>离开阶段时间。</summary>
    public DateTime? EndedAt { get; }

    /// <summary>阶段停留时长。</summary>
    public string DurationText { get; }
}
