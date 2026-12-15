using System.Windows;
using HangRuiBendApp.Infrastructure;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Modules.Bending.Views;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation.Regions;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

public sealed class ProcessParametersViewModel : BindableBase
{
    private readonly ITubeProgramService _programService;
    private readonly IRegionManager _regionManager;
    private BendPoint? _selectedPoint;
    private string _statusMessage = "已加载模拟程序 P342.5，未连接设备。";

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

    public TubeProgram Program { get; }

    public BendPoint? SelectedPoint
    {
        get => _selectedPoint;
        set => SetProperty(ref _selectedPoint, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public DelegateCommand OpenCommand { get; }

    public DelegateCommand SaveCommand { get; }

    public DelegateCommand SaveAsCommand { get; }

    public DelegateCommand ResetReportCommand { get; }

    public DelegateCommand StartCycleCommand { get; }

    public DelegateCommand CloseCommand { get; }

    public DelegateCommand MeasureClrCommand { get; }

    public DelegateCommand AngleCorrectionCommand { get; }

    private void Open()
    {
        StatusMessage = $"打开程序：{Program.Parameters.ProgramPath}（模拟）";
    }

    private void Save()
    {
        _programService.Save(Program);
        StatusMessage = $"已保存程序 P{Program.Parameters.PartNumber}，完成计数 {Program.Parameters.CompletedCount}。";
    }

    private void SaveAs()
    {
        StatusMessage = "另存为功能为占位操作，尚未接入文件对话框。";
    }

    private void ResetReport()
    {
        StatusMessage = "F1 报告已复位（模拟）。";
    }

    private void StartCycle()
    {
        StatusMessage = "已下发开始循环指令（模拟），未连接实际设备。";
    }

    private void Close()
    {
        _regionManager.RequestNavigate(RegionNames.Content, ViewNames.MachineDashboard);
    }

    private void MeasureClr()
    {
        StatusMessage = $"CLR 测量值：{Program.Calibration.MeasuredClr:F2} mm（模拟）。";
    }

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
            StatusMessage = $"角度矫正已应用：D1={dialogViewModel.D1:F1} mm，D2={dialogViewModel.D2:F1} mm，角度={dialogViewModel.AngleCorrection:F1}°。";
        }
    }
}
