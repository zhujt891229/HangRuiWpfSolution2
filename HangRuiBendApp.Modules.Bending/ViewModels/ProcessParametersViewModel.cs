using System.Windows;
using HangRuiBendApp.Infrastructure;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Modules.Bending.Views;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation.Regions;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 弯管参数 ViewModel：展示管件加工程序的工艺参数、标定参数与折弯点，并提供保存、测量与矫正入口。
/// </summary>
public sealed class ProcessParametersViewModel : BindableBase
{
    /// <summary>管件加工程序服务，提供当前程序。</summary>
    private readonly ITubeProgramService _programService;

    /// <summary>Prism 区域管理器，用于页面跳转。</summary>
    private readonly IRegionManager _regionManager;

    /// <summary>当前选中的折弯点。</summary>
    private BendPoint? _selectedPoint;

    /// <summary>状态提示文字。</summary>
    private string _statusMessage = "Simulated program P342.5 loaded; no device connected.";

    /// <summary>
    /// 创建 ViewModel、加载当前程序并注册命令。
    /// </summary>
    /// <param name="programService">管件加工程序服务。</param>
    /// <param name="regionManager">Prism 区域管理器。</param>
    public ProcessParametersViewModel(ITubeProgramService programService, IRegionManager regionManager)
    {
        _programService = programService;
        _regionManager = regionManager;
        Program = programService.GetCurrentProgram();
        SelectedPoint = Program.Points.FirstOrDefault();

        OpenCommand = new DelegateCommand(Open);
        SaveCommand = new DelegateCommand(Save);
        SaveAsCommand = new DelegateCommand(SaveAs);
        ResetReportCommand = new DelegateCommand(ResetReport);
        StartCycleCommand = new DelegateCommand(StartCycle);
        CloseCommand = new DelegateCommand(Close);
        MeasureClrCommand = new DelegateCommand(MeasureClr);
        AngleCorrectionCommand = new DelegateCommand(OpenAngleCorrection);
    }

    /// <summary>当前加工程序（含工艺参数、标定参数与折弯点）。</summary>
    public TubeProgram Program { get; }

    /// <summary>当前选中的折弯点。</summary>
    public BendPoint? SelectedPoint
    {
        get => _selectedPoint;
        set => SetProperty(ref _selectedPoint, value);
    }

    /// <summary>状态提示文字。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>打开程序的命令。</summary>
    public DelegateCommand OpenCommand { get; }

    /// <summary>保存程序的命令。</summary>
    public DelegateCommand SaveCommand { get; }

    /// <summary>另存为程序的命令（占位）。</summary>
    public DelegateCommand SaveAsCommand { get; }

    /// <summary>复位 F1 报告的命令。</summary>
    public DelegateCommand ResetReportCommand { get; }

    /// <summary>开始循环的命令（模拟）。</summary>
    public DelegateCommand StartCycleCommand { get; }

    /// <summary>关闭页面并返回总览的命令。</summary>
    public DelegateCommand CloseCommand { get; }

    /// <summary>测量 CLR 的命令。</summary>
    public DelegateCommand MeasureClrCommand { get; }

    /// <summary>打开角度矫正对话框的命令。</summary>
    public DelegateCommand AngleCorrectionCommand { get; }

    /// <summary>打开程序（模拟）。</summary>
    private void Open()
    {
        StatusMessage = $"Open program: {Program.Parameters.ProgramPath} (simulation)";
    }

    /// <summary>保存当前程序。</summary>
    private void Save()
    {
        _programService.Save(Program);
        StatusMessage = $"Program P{Program.Parameters.PartNumber} saved; completed count {Program.Parameters.CompletedCount}.";
    }

    /// <summary>另存为（占位操作，尚未接入文件对话框）。</summary>
    private void SaveAs()
    {
        StatusMessage = "Save As is a placeholder and not yet connected to a file dialog.";
    }

    /// <summary>复位 F1 报告（模拟）。</summary>
    private void ResetReport()
    {
        StatusMessage = "F1 report reset (simulation).";
    }

    /// <summary>下发开始循环指令（模拟）。</summary>
    private void StartCycle()
    {
        StatusMessage = "Start cycle command sent (simulation); no physical device connected.";
    }

    /// <summary>关闭页面并返回设备总览。</summary>
    private void Close()
    {
        _regionManager.RequestNavigate(RegionNames.Content, ViewNames.MachineDashboard);
    }

    /// <summary>显示当前 CLR 测量值（模拟）。</summary>
    private void MeasureClr()
    {
        StatusMessage = $"CLR measured value: {Program.Calibration.MeasuredClr:F2} mm (simulation).";
    }

    /// <summary>打开角度矫正对话框，并在确认后回写矫正结果说明。</summary>
    private void OpenAngleCorrection()
    {
        var dialogViewModel = new AngleCorrectionViewModel();
        var dialog = new AngleCorrectionWindow
        {
            Owner = Application.Current.MainWindow,
            DataContext = dialogViewModel
        };

        if (dialog.ShowDialog() == true)
        {
            StatusMessage = $"Angle correction applied: D1={dialogViewModel.D1:F1} mm, D2={dialogViewModel.D2:F1} mm, angle={dialogViewModel.AngleCorrection:F1}°.";
        }
    }
}
