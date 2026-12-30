using System.Collections.ObjectModel;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 分页查询 ViewModel 基类：提供每页条数选择（10/15/20/30）、翻页、页码跳转与分页状态。
/// 支持内存分页（<see cref="SetPageSource{T}"/>）与数据库分页（<see cref="SetPagedQuery{T}"/>）。
/// 查询与翻页成功后可通过 <see cref="ITipsService"/> 弹出轻量提示。
/// </summary>
public abstract class PagedViewModelBase : BindableBase
{
    private readonly ITipsService? _tipsService;
    private Action? _fillPage;
    private int _selectedPageSize = 10;
    private int _currentPage = 1;
    private int _filteredCount;
    private int _totalPages = 1;
    private string _pageInput = "1";

    /// <summary>创建分页基类并初始化翻页命令。</summary>
    /// <param name="tipsService">轻量提示服务，可为空。</param>
    protected PagedViewModelBase(ITipsService? tipsService = null)
    {
        _tipsService = tipsService;
        PageSizeOptions = new[] { 10, 15, 20, 30 };
        PreviousPageCommand = new DelegateCommand(PreviousPage, () => CurrentPage > 1);
        NextPageCommand = new DelegateCommand(NextPage, () => CurrentPage < TotalPages);
        GoToPageCommand = new DelegateCommand(GoToPage);
    }

    /// <summary>查询成功后弹出的提示内容；由派生类提供，返回空则不弹。</summary>
    protected virtual string? QueryTipMessage => null;

    /// <summary>弹出查询成功的轻量提示。</summary>
    protected void ShowQueryTip()
    {
        var message = QueryTipMessage;
        if (!string.IsNullOrWhiteSpace(message))
        {
            _tipsService?.ShowSuccess(message);
        }
    }

    /// <summary>弹出翻页/跳转成功的分页提示，与上一次业务操作的 StatusMessage 解耦。</summary>
    protected void ShowPagedTip()
    {
        _tipsService?.ShowSuccess($"Page {CurrentPage} of {TotalPages} ({FilteredCount} records)");
    }

    /// <summary>弹出查询失败的轻量提示，并返回可直接显示的状态文案。</summary>
    /// <param name="exception">导致查询失败的异常。</param>
    protected string ShowQueryError(Exception exception)
    {
        var message = $"Query failed: {exception.Message}";
        _tipsService?.ShowError(message);
        return message;
    }

    /// <summary>可选的每页显示条数。</summary>
    public IReadOnlyList<int> PageSizeOptions { get; }

    /// <summary>当前每页显示条数。</summary>
    public int SelectedPageSize
    {
        get => _selectedPageSize;
        set
        {
            if (SetProperty(ref _selectedPageSize, value) && value > 0)
            {
                TotalPages = Math.Max(1, (int)Math.Ceiling(FilteredCount / (double)value));
                CurrentPage = 1;
                ExecutePagedQuery();
            }
        }
    }

    /// <summary>当前页序号，从 1 开始。</summary>
    public int CurrentPage
    {
        get => _currentPage;
        private set => SetProperty(ref _currentPage, value);
    }

    /// <summary>筛选后的总条数。</summary>
    public int FilteredCount
    {
        get => _filteredCount;
        private set => SetProperty(ref _filteredCount, value);
    }

    /// <summary>总页数，至少为 1。</summary>
    public int TotalPages
    {
        get => _totalPages;
        private set => SetProperty(ref _totalPages, value);
    }

    /// <summary>分页信息文字。</summary>
    public string PageSummary => $"{CurrentPage} / {TotalPages} ({FilteredCount})";

    /// <summary>是否存在上一页。</summary>
    public bool HasPreviousPage => CurrentPage > 1;

    /// <summary>是否存在下一页。</summary>
    public bool HasNextPage => CurrentPage < TotalPages;

    /// <summary>上一页命令。</summary>
    public DelegateCommand PreviousPageCommand { get; }

    /// <summary>下一页命令。</summary>
    public DelegateCommand NextPageCommand { get; }

    /// <summary>用户输入的目标页码。</summary>
    public string PageInput
    {
        get => _pageInput;
        set => SetProperty(ref _pageInput, value);
    }

    /// <summary>跳转到输入页码的命令。</summary>
    public DelegateCommand GoToPageCommand { get; }

    /// <summary>
    /// 使用内存中的完整结果更新分页，并填充当前页到绑定集合。
    /// </summary>
    /// <typeparam name="T">数据类型。</typeparam>
    /// <param name="source">筛选后的完整数据。</param>
    /// <param name="target">绑定到 DataGrid 的集合。</param>
    protected void SetPageSource<T>(IReadOnlyList<T> source, ObservableCollection<T> target)
    {
        var list = source.ToList();
        SetPageState(list.Count);
        _fillPage = () =>
        {
            target.Clear();
            var start = (CurrentPage - 1) * SelectedPageSize;
            var end = Math.Min(start + SelectedPageSize, list.Count);
            for (var index = start; index < end; index++)
            {
                target.Add(list[index]);
            }
        };
        UpdatePagination();
    }

    /// <summary>
    /// 使用分页查询加载当前页数据（用于数据库分页）。
    /// </summary>
    /// <typeparam name="T">数据类型。</typeparam>
    /// <param name="totalCount">满足条件的总条数，由调用方统计后传入。</param>
    /// <param name="loadPage">按页码与每页条数加载该页数据的委托。</param>
    /// <param name="target">绑定到 DataGrid 的集合。</param>
    protected void SetPagedQuery<T>(
        int totalCount,
        Func<int, int, IReadOnlyList<T>> loadPage,
        ObservableCollection<T> target)
    {
        SetPageState(totalCount);
        _fillPage = () =>
        {
            target.Clear();
            foreach (var item in loadPage(CurrentPage, SelectedPageSize))
            {
                target.Add(item);
            }
        };
        UpdatePagination();
    }

    private void SetPageState(int filteredCount)
    {
        FilteredCount = filteredCount;
        TotalPages = Math.Max(1, (int)Math.Ceiling(filteredCount / (double)SelectedPageSize));
        if (CurrentPage > TotalPages)
        {
            CurrentPage = TotalPages;
        }
    }

    /// <summary>执行分页加载：成功弹分页提示，失败弹失败提示并更新状态。</summary>
    protected void ExecutePagedQuery()
    {
        try
        {
            UpdatePagination();
            ShowPagedTip();
        }
        catch (Exception ex)
        {
            SetQueryErrorStatus(ShowQueryError(ex));
        }
    }

    /// <summary>查询失败时更新状态文案；由派生类重写。</summary>
    /// <param name="message">失败提示文案。</param>
    protected virtual void SetQueryErrorStatus(string message) { }

    private void PreviousPage()
    {
        if (CurrentPage > 1)
        {
            CurrentPage--;
            ExecutePagedQuery();
        }
    }

    private void NextPage()
    {
        if (CurrentPage < TotalPages)
        {
            CurrentPage++;
            ExecutePagedQuery();
        }
    }

    /// <summary>跳转到输入页码：小于等于 1 跳第一页，大于等于总页数跳最后一页。</summary>
    private void GoToPage()
    {
        if (!int.TryParse(PageInput?.Trim(), out var target))
        {
            PageInput = CurrentPage.ToString();
            return;
        }

        var page = Math.Clamp(target, 1, TotalPages);
        CurrentPage = page;
        PageInput = page.ToString();
        ExecutePagedQuery();
    }

    /// <summary>重置到第一页（查询条件变化时调用）。</summary>
    protected void ResetToFirstPage() => _currentPage = 1;

    /// <summary>刷新当前页数据并同步分页状态与命令。</summary>
    private void UpdatePagination()
    {
        _fillPage?.Invoke();

        RaisePropertyChanged(nameof(CurrentPage));
        RaisePropertyChanged(nameof(FilteredCount));
        RaisePropertyChanged(nameof(TotalPages));
        RaisePropertyChanged(nameof(PageSummary));
        RaisePropertyChanged(nameof(HasPreviousPage));
        RaisePropertyChanged(nameof(HasNextPage));
        PageInput = CurrentPage.ToString();
        PreviousPageCommand.RaiseCanExecuteChanged();
        NextPageCommand.RaiseCanExecuteChanged();
    }
}
