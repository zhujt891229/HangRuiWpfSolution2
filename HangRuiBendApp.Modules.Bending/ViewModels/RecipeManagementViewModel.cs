using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Core.Models;
using HangRuiBendApp.Core.Services;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;
using HangRuiBendApp.Modules.Bending.Views;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 配方管理 ViewModel：按条件查询配方，并通过弹窗新增、编辑、删除配方。
/// </summary>
public sealed class RecipeManagementViewModel : PagedViewModelBase, IDestructible
{
    private readonly IRecipeService _recipeService;
    private readonly IAuthService _authService;
    private readonly IOperationLogService _operationLogService;
    private readonly IBendCompensationService _compensationService;
    private readonly ITipsService _tipsService;
    private readonly List<BendRecipe> _allRecipes = new();

    private BendRecipe? _selectedRecipe;
    private string _queryText = string.Empty;
    private string _bendModeFilter = "All";
    private string _statusMessage = string.Empty;

    /// <summary>
    /// 创建配方管理 ViewModel。
    /// </summary>
    /// <param name="recipeService">配方服务。</param>
    /// <param name="authService">认证服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    /// <param name="compensationService">推弯补偿计算服务。</param>
    /// <param name="tipsService">轻量提示服务。</param>
    public RecipeManagementViewModel(
        IRecipeService recipeService,
        IAuthService authService,
        IOperationLogService operationLogService,
        IBendCompensationService compensationService,
        ITipsService tipsService)
        : base(tipsService)
    {
        _recipeService = recipeService;
        _authService = authService;
        _operationLogService = operationLogService;
        _compensationService = compensationService;
        _tipsService = tipsService;

        Recipes = new ObservableCollection<BendRecipe>();
        QueryCommand = new DelegateCommand(() =>
        {
            try
            {
                ResetToFirstPage();
                ApplyQuery();
                ShowQueryTip();
            }
            catch (Exception ex)
            {
                SetQueryErrorStatus(ShowQueryError(ex));
            }
        });
        AddCommand = new DelegateCommand(AddRecipe, () => HasManagePermission);
        EditCommand = new DelegateCommand(EditRecipe, CanEditOrDelete);
        DeleteCommand = new DelegateCommand(DeleteRecipe, CanEditOrDelete);

        _recipeService.Changed += OnRecipesChanged;
        _authService.AuthChanged += OnAuthChanged;

        Refresh();
        StatusMessage = HasManagePermission
            ? "Enter a condition to query part parameters, or click \"Add\" to create one."
            : "Your account has no part parameter edit permission; view only.";
    }

    /// <summary>当前显示的配方列表。</summary>
    public ObservableCollection<BendRecipe> Recipes { get; }

    /// <summary>当前选中的配方。</summary>
    public BendRecipe? SelectedRecipe
    {
        get => _selectedRecipe;
        set
        {
            if (SetProperty(ref _selectedRecipe, value))
            {
                RaiseCommands();
            }
        }
    }

    /// <summary>查询条件。</summary>
    public string QueryText
    {
        get => _queryText;
        set => SetProperty(ref _queryText, value);
    }

    /// <summary>弯曲模式筛选选项。</summary>
    public IReadOnlyList<string> BendModeFilterOptions { get; } = new[] { "All", "Push Bending", "Pull Bending" };

    /// <summary>当前弯曲模式筛选条件。</summary>
    public string BendModeFilter
    {
        get => _bendModeFilter;
        set => SetProperty(ref _bendModeFilter, value);
    }

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>当前账号是否有配方管理权限。</summary>
    public bool HasManagePermission => PermissionPolicy.CanManageRecipes(_authService.CurrentUser?.Role);

    /// <summary>查询配方命令。</summary>
    public DelegateCommand QueryCommand { get; }

    /// <summary>新增配方命令。</summary>
    public DelegateCommand AddCommand { get; }

    /// <summary>编辑配方命令。</summary>
    public DelegateCommand EditCommand { get; }

    /// <summary>删除配方命令。</summary>
    public DelegateCommand DeleteCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _recipeService.Changed -= OnRecipesChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    /// <summary>查询成功后的提示内容。</summary>
    protected override string? QueryTipMessage => StatusMessage;

    /// <inheritdoc />
    protected override void SetQueryErrorStatus(string message) => StatusMessage = message;

    /// <summary>按查询条件过滤配方。</summary>
    private void ApplyQuery()
    {
        var keyword = QueryText.Trim();
        var mode = BendModeFilter?.Trim() ?? string.Empty;
        var filterByMode = !string.IsNullOrWhiteSpace(mode)
                           && !string.Equals(mode, "All", StringComparison.Ordinal);
        Recipes.Clear();

        var matched = _allRecipes.Where(item =>
        {
            var matchesKeyword = string.IsNullOrWhiteSpace(keyword)
                                 || item.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                                 || item.Material.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                                 || item.BendMode.Contains(keyword, StringComparison.OrdinalIgnoreCase);

            // 兼容旧数据中“拉弯（模弯）”的写法，按前缀匹配当前“拉弯”选项。
            var matchesMode = !filterByMode
                              || item.BendMode.Contains(mode, StringComparison.OrdinalIgnoreCase);

            return matchesKeyword && matchesMode;
        });

        SetPageSource(matched.ToList(), Recipes);

        SelectedRecipe = null;
        StatusMessage = string.IsNullOrWhiteSpace(keyword) && !filterByMode
            ? $"{FilteredCount} recipes in total."
            : $"{FilteredCount} matching recipes found.";
    }

    /// <summary>新增配方。</summary>
    private void AddRecipe()
    {
        var viewModel = new RecipeEditViewModel(
            null,
            true,
            _compensationService,
            _recipeService.Recipes.Select(item => item.Name));
        if (!ShowEditor(viewModel))
        {
            return;
        }

        var recipe = viewModel.ToRecipe();
        try
        {
            _recipeService.AddOrUpdate(recipe);
        }
        catch (InvalidOperationException ex)
        {
            StatusMessage = ex.Message;
            _tipsService.ShowError(StatusMessage);
            return;
        }

        Refresh();
        SelectedRecipe = Recipes.FirstOrDefault(item => item.Id == recipe.Id);
        StatusMessage = $"Recipe \"{recipe.Name}\" added to the database.";
        _tipsService.ShowSuccess(StatusMessage);
        _operationLogService.Log("Recipe", StatusMessage);
    }

    /// <summary>编辑当前选中配方。</summary>
    private void EditRecipe()
    {
        if (SelectedRecipe is null)
        {
            return;
        }

        var existingNames = _recipeService.Recipes
            .Where(item => !string.Equals(item.Id, SelectedRecipe.Id, StringComparison.OrdinalIgnoreCase))
            .Select(item => item.Name);
        var viewModel = new RecipeEditViewModel(
            SelectedRecipe,
            false,
            _compensationService,
            existingNames);
        if (!ShowEditor(viewModel))
        {
            return;
        }

        var recipe = viewModel.ToRecipe();
        try
        {
            _recipeService.AddOrUpdate(recipe);
        }
        catch (InvalidOperationException ex)
        {
            StatusMessage = ex.Message;
            _tipsService.ShowError(StatusMessage);
            return;
        }

        Refresh();
        SelectedRecipe = Recipes.FirstOrDefault(item => item.Id == recipe.Id);
        StatusMessage = $"Recipe \"{recipe.Name}\" updated in the database.";
        _tipsService.ShowSuccess(StatusMessage);
        _operationLogService.Log("Recipe", StatusMessage);
    }

    /// <summary>删除当前选中配方。</summary>
    private void DeleteRecipe()
    {
        if (SelectedRecipe is null)
        {
            return;
        }

        var name = SelectedRecipe.Name;
        var confirm = LocalizationManager.Translate($"Delete recipe \"{name}\"? This operation cannot be undone.");
        if (MessageBox.Show(
                confirm,
                LocalizationManager.Translate("Part Parameter Management"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        _recipeService.Delete(SelectedRecipe.Id);
        Refresh();
        StatusMessage = $"Recipe \"{name}\" deleted.";
        _tipsService.ShowSuccess(StatusMessage);
        _operationLogService.Log("Recipe", StatusMessage);
    }

    /// <summary>显示配方编辑弹窗。</summary>
    /// <param name="viewModel">弹窗 ViewModel。</param>
    /// <returns>点击保存返回 true。</returns>
    private static bool ShowEditor(RecipeEditViewModel viewModel)
    {
        var window = new RecipeEditWindow
        {
            Owner = Application.Current.MainWindow,
            DataContext = viewModel
        };
        return window.ShowDialog() == true;
    }

    /// <summary>是否允许编辑或删除配方。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanEditOrDelete() => HasManagePermission && SelectedRecipe is not null;

    /// <summary>刷新配方列表。</summary>
    private void Refresh()
    {
        var selectedId = SelectedRecipe?.Id;
        _allRecipes.Clear();
        _allRecipes.AddRange(_recipeService.Recipes);
        ApplyQuery();
        SelectedRecipe = _allRecipes.FirstOrDefault(item =>
            string.Equals(item.Id, selectedId, StringComparison.OrdinalIgnoreCase));
        RaisePropertyChanged(nameof(HasManagePermission));
        RaiseCommands();
    }

    /// <summary>刷新命令可用状态。</summary>
    private void RaiseCommands()
    {
        AddCommand.RaiseCanExecuteChanged();
        EditCommand.RaiseCanExecuteChanged();
        DeleteCommand.RaiseCanExecuteChanged();
    }

    /// <summary>配方集合变化回调。</summary>
    private void OnRecipesChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(Refresh);
    }

    /// <summary>登录状态变化回调。</summary>
    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            RaisePropertyChanged(nameof(HasManagePermission));
            RaiseCommands();
        });
    }
}
