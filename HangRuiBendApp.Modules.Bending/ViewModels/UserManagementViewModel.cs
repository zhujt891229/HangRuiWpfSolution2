using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using HangRuiBendApp.Localization;
using HangRuiBendApp.Modules.Bending.Views;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 用户管理 ViewModel：提供查询、新增、编辑、删除；新增与编辑通过弹窗完成。
/// </summary>
public sealed class UserManagementViewModel : BindableBase, IDestructible
{
    /// <summary>认证服务。</summary>
    private readonly IAuthService _authService;

    /// <summary>操作日志服务。</summary>
    private readonly IOperationLogService _operationLogService;

    /// <summary>轻量提示服务。</summary>
    private readonly ITipsService _tipsService;

    /// <summary>全部用户，未经过滤。</summary>
    private readonly List<UserAccount> _allUsers = new();

    /// <summary>当前选中的用户。</summary>
    private UserAccount? _selectedUser;

    /// <summary>查询条件。</summary>
    private string _queryText = string.Empty;

    /// <summary>状态提示。</summary>
    private string _statusMessage = string.Empty;

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="authService">认证服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    /// <param name="tipsService">轻量提示服务。</param>
    public UserManagementViewModel(
        IAuthService authService,
        IOperationLogService operationLogService,
        ITipsService tipsService)
    {
        _authService = authService;
        _operationLogService = operationLogService;
        _tipsService = tipsService;

        Users = new ObservableCollection<UserAccount>();

        QueryCommand = new DelegateCommand(ApplyQuery);
        AddCommand = new DelegateCommand(AddUser, () => HasManagePermission);
        EditCommand = new DelegateCommand(EditUser, CanEditOrDelete);
        DeleteCommand = new DelegateCommand(DeleteUser, CanEditOrDelete);

        _authService.UsersChanged += OnUsersChanged;
        _authService.AuthChanged += OnAuthChanged;

        Refresh();
        StatusMessage = HasManagePermission
            ? "Enter a condition to query users, or click \"Add\" to create an account."
            : "The current account has no user management permission and is read-only.";
    }

    /// <summary>当前显示的用户列表。</summary>
    public ObservableCollection<UserAccount> Users { get; }

    /// <summary>当前选中的用户。</summary>
    public UserAccount? SelectedUser
    {
        get => _selectedUser;
        set
        {
            if (SetProperty(ref _selectedUser, value))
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

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>当前账号是否有用户管理权限。</summary>
    public bool HasManagePermission => PermissionPolicy.CanManageUsers(_authService.CurrentUser?.Role);

    /// <summary>查询用户命令。</summary>
    public DelegateCommand QueryCommand { get; }

    /// <summary>新增用户命令。</summary>
    public DelegateCommand AddCommand { get; }

    /// <summary>编辑用户命令。</summary>
    public DelegateCommand EditCommand { get; }

    /// <summary>删除用户命令。</summary>
    public DelegateCommand DeleteCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _authService.UsersChanged -= OnUsersChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    /// <summary>按查询条件过滤用户。</summary>
    private void ApplyQuery()
    {
        var keyword = QueryText.Trim();
        Users.Clear();

        var matched = _allUsers.Where(item =>
            string.IsNullOrWhiteSpace(keyword)
            || item.UserName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.DisplayName.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.RoleText.Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.Role.ToString().Contains(keyword, StringComparison.OrdinalIgnoreCase)
            || item.StatusText.Contains(keyword, StringComparison.OrdinalIgnoreCase));

        foreach (var user in matched)
        {
            Users.Add(user);
        }

        SelectedUser = null;
        StatusMessage = string.IsNullOrWhiteSpace(keyword)
            ? $"{Users.Count} users in total."
            : $"{Users.Count} matching users found.";
    }

    /// <summary>新增用户。</summary>
    private void AddUser()
    {
        var viewModel = new UserEditViewModel(null, true);
        if (!ShowEditor(viewModel))
        {
            return;
        }

        var account = viewModel.ToAccount();
        if (!_authService.AddUser(account))
        {
            StatusMessage = "Save failed: duplicate login name or account protection rule violation.";
            return;
        }

        Refresh();
        StatusMessage = $"User \"{account.UserName}\" added to the database.";
        _tipsService.ShowSuccess(StatusMessage);
        _operationLogService.Log("User Management", StatusMessage);
    }

    /// <summary>编辑当前选中用户。</summary>
    private void EditUser()
    {
        if (SelectedUser is null)
        {
            return;
        }

        var originalUserName = SelectedUser.UserName;
        var viewModel = new UserEditViewModel(SelectedUser, false);
        if (!ShowEditor(viewModel))
        {
            return;
        }

        var account = viewModel.ToAccount();
        if (!_authService.UpdateUser(originalUserName, account))
        {
            StatusMessage = "Save failed: duplicate login name or account protection rule violation.";
            return;
        }

        Refresh();
        StatusMessage = $"User \"{account.UserName}\" updated in the database.";
        _tipsService.ShowSuccess(StatusMessage);
        _operationLogService.Log("User Management", StatusMessage);
    }

    /// <summary>删除当前选中用户。</summary>
    private void DeleteUser()
    {
        if (SelectedUser is null)
        {
            return;
        }

        var name = SelectedUser.UserName;
        var confirm = LocalizationManager.Translate($"Delete user \"{name}\"? This operation cannot be undone.");
        if (MessageBox.Show(
                confirm,
                LocalizationManager.Translate("User Management"),
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        if (!_authService.DeleteUser(name))
        {
            StatusMessage = "Delete failed: cannot delete the current user or the last administrator.";
            return;
        }

        Refresh();
        StatusMessage = $"User \"{name}\" deleted.";
        _tipsService.ShowSuccess(StatusMessage);
        _operationLogService.Log("User Management", StatusMessage);
    }

    /// <summary>显示用户编辑弹窗。</summary>
    /// <param name="viewModel">编辑弹窗 ViewModel。</param>
    /// <returns>用户点击确定返回 true。</returns>
    private static bool ShowEditor(UserEditViewModel viewModel)
    {
        var window = new UserEditWindow
        {
            Owner = Application.Current.MainWindow,
            DataContext = viewModel
        };
        return window.ShowDialog() == true;
    }

    /// <summary>是否允许编辑或删除：需管理权限且已选中用户。</summary>
    /// <returns>允许返回 true。</returns>
    private bool CanEditOrDelete() => HasManagePermission && SelectedUser is not null;

    /// <summary>刷新用户列表。</summary>
    private void Refresh()
    {
        var selectedName = SelectedUser?.UserName;
        _allUsers.Clear();
        _allUsers.AddRange(_authService.Users);
        ApplyQuery();

        SelectedUser = _allUsers.FirstOrDefault(item =>
            string.Equals(item.UserName, selectedName, StringComparison.OrdinalIgnoreCase));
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

    /// <summary>用户列表变化回调。</summary>
    private void OnUsersChanged(object? sender, EventArgs e)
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
