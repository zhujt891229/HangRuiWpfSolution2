using System.Collections.ObjectModel;
using System.Windows;
using HangRuiBendApp.Infrastructure.Models;
using HangRuiBendApp.Infrastructure.Services;
using Prism.Commands;
using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 用户管理 ViewModel：管理登录账户、角色与启用状态，修改后持久化到 users.json。
/// </summary>
public sealed class UserManagementViewModel : BindableBase, IDestructible
{
    /// <summary>认证服务。</summary>
    private readonly IAuthService _authService;

    /// <summary>操作日志服务。</summary>
    private readonly IOperationLogService _operationLogService;

    /// <summary>当前选中的用户。</summary>
    private UserAccount? _selectedUser;

    /// <summary>正在编辑的原登录名；为空表示新增模式。</summary>
    private string? _originalUserName;

    /// <summary>编辑区登录名。</summary>
    private string _editUserName = string.Empty;

    /// <summary>编辑区显示名称。</summary>
    private string _editDisplayName = string.Empty;

    /// <summary>编辑区密码。</summary>
    private string _editPassword = string.Empty;

    /// <summary>编辑区角色。</summary>
    private UserRole _editRole = UserRole.Operator;

    /// <summary>编辑区启用状态。</summary>
    private bool _editEnabled = true;

    /// <summary>状态提示。</summary>
    private string _statusMessage = string.Empty;

    /// <summary>
    /// 创建 ViewModel。
    /// </summary>
    /// <param name="authService">认证服务。</param>
    /// <param name="operationLogService">操作日志服务。</param>
    public UserManagementViewModel(IAuthService authService, IOperationLogService operationLogService)
    {
        _authService = authService;
        _operationLogService = operationLogService;

        Users = new ObservableCollection<UserAccount>();
        Roles = Enum.GetValues<UserRole>().ToList();

        NewCommand = new DelegateCommand(BeginNew, () => HasManagePermission);
        SaveCommand = new DelegateCommand(Save, CanSave);
        DeleteCommand = new DelegateCommand(Delete, CanDelete);

        _authService.UsersChanged += OnUsersChanged;
        _authService.AuthChanged += OnAuthChanged;

        Refresh();
        ResetEdit();
        StatusMessage = HasManagePermission
            ? "选择左侧用户进行编辑，或点击“新增用户”。"
            : "当前账号没有用户管理权限，仅可查看。";
    }

    /// <summary>用户列表。</summary>
    public ObservableCollection<UserAccount> Users { get; }

    /// <summary>可选角色列表。</summary>
    public IReadOnlyList<UserRole> Roles { get; }

    /// <summary>当前选中的用户。</summary>
    public UserAccount? SelectedUser
    {
        get => _selectedUser;
        set
        {
            if (SetProperty(ref _selectedUser, value) && value is not null)
            {
                OriginalUserName = value.UserName;
                EditUserName = value.UserName;
                EditDisplayName = value.DisplayName;
                EditPassword = value.Password;
                EditRole = value.Role;
                EditEnabled = value.IsEnabled;
            }

            RaiseCommands();
        }
    }

    /// <summary>正在编辑的原登录名；为空表示新增。</summary>
    public string? OriginalUserName
    {
        get => _originalUserName;
        private set
        {
            if (SetProperty(ref _originalUserName, value))
            {
                RaisePropertyChanged(nameof(EditorTitle));
            }
        }
    }

    /// <summary>编辑区标题。</summary>
    public string EditorTitle => OriginalUserName is null ? "新增用户" : $"编辑用户：{OriginalUserName}";

    /// <summary>编辑区登录名。</summary>
    public string EditUserName
    {
        get => _editUserName;
        set
        {
            if (SetProperty(ref _editUserName, value))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>编辑区显示名称。</summary>
    public string EditDisplayName
    {
        get => _editDisplayName;
        set
        {
            if (SetProperty(ref _editDisplayName, value))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>编辑区密码。</summary>
    public string EditPassword
    {
        get => _editPassword;
        set
        {
            if (SetProperty(ref _editPassword, value))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>编辑区角色。</summary>
    public UserRole EditRole
    {
        get => _editRole;
        set => SetProperty(ref _editRole, value);
    }

    /// <summary>编辑区启用状态。</summary>
    public bool EditEnabled
    {
        get => _editEnabled;
        set => SetProperty(ref _editEnabled, value);
    }

    /// <summary>状态提示。</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>当前账号是否有用户管理权限。</summary>
    public bool HasManagePermission => _authService.HasPermission(Permission.ManageUsers);

    /// <summary>新增用户命令。</summary>
    public DelegateCommand NewCommand { get; }

    /// <summary>保存用户命令。</summary>
    public DelegateCommand SaveCommand { get; }

    /// <summary>删除用户命令。</summary>
    public DelegateCommand DeleteCommand { get; }

    /// <summary>页面销毁时解除事件订阅。</summary>
    public void Destroy()
    {
        _authService.UsersChanged -= OnUsersChanged;
        _authService.AuthChanged -= OnAuthChanged;
    }

    /// <summary>进入新增模式并清空编辑区。</summary>
    private void BeginNew()
    {
        SelectedUser = null;
        ResetEdit();
        StatusMessage = "已进入新增模式，填写信息后点击“保存用户”。";
    }

    /// <summary>保存编辑区内容：原登录名为空则新增，否则更新。</summary>
    private void Save()
    {
        var account = new UserAccount
        {
            UserName = EditUserName.Trim(),
            DisplayName = EditDisplayName.Trim(),
            Password = EditPassword,
            Role = EditRole,
            IsEnabled = EditEnabled
        };

        var success = OriginalUserName is null
            ? _authService.AddUser(account)
            : _authService.UpdateUser(OriginalUserName, account);

        if (!success)
        {
            StatusMessage = "保存失败：登录名重复或必填项为空。";
            return;
        }

        StatusMessage = $"用户“{account.UserName}”已保存并写入 users.json。";
        _operationLogService.Log("用户管理", StatusMessage);
        if (OriginalUserName is not null)
        {
            OriginalUserName = account.UserName;
        }

        Refresh();
    }

    /// <summary>删除当前选中的用户。</summary>
    private void Delete()
    {
        if (SelectedUser is null)
        {
            return;
        }

        var name = SelectedUser.UserName;
        if (_authService.DeleteUser(name))
        {
            StatusMessage = $"用户“{name}”已删除。";
            _operationLogService.Log("用户管理", StatusMessage);
            SelectedUser = null;
            ResetEdit();
            Refresh();
        }
        else
        {
            StatusMessage = "删除失败：不能删除当前登录用户或最后一个管理员。";
        }
    }

    /// <summary>是否允许保存：需管理权限与完整必填字段。</summary>
    private bool CanSave() =>
        HasManagePermission
        && !string.IsNullOrWhiteSpace(EditUserName)
        && !string.IsNullOrWhiteSpace(EditDisplayName)
        && !string.IsNullOrWhiteSpace(EditPassword);

    /// <summary>是否允许删除：需管理权限且已选中用户。</summary>
    private bool CanDelete() => HasManagePermission && SelectedUser is not null;

    /// <summary>清空编辑区并回到新增状态。</summary>
    private void ResetEdit()
    {
        OriginalUserName = null;
        EditUserName = string.Empty;
        EditDisplayName = string.Empty;
        EditPassword = string.Empty;
        EditRole = UserRole.Operator;
        EditEnabled = true;
        RaiseCommands();
    }

    /// <summary>刷新用户列表并保持当前选择。</summary>
    private void Refresh()
    {
        var selectedName = SelectedUser?.UserName;
        Users.Clear();
        foreach (var user in _authService.Users)
        {
            Users.Add(user);
        }

        SelectedUser = Users.FirstOrDefault(item =>
            string.Equals(item.UserName, selectedName, StringComparison.OrdinalIgnoreCase));
        RaisePropertyChanged(nameof(HasManagePermission));
        RaiseCommands();
    }

    /// <summary>刷新命令可用状态。</summary>
    private void RaiseCommands()
    {
        NewCommand.RaiseCanExecuteChanged();
        SaveCommand.RaiseCanExecuteChanged();
        DeleteCommand.RaiseCanExecuteChanged();
    }

    /// <summary>用户列表变化回调。</summary>
    private void OnUsersChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(Refresh);
    }

    /// <summary>登录状态变化回调：刷新权限提示。</summary>
    private void OnAuthChanged(object? sender, EventArgs e)
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            RaisePropertyChanged(nameof(HasManagePermission));
            RaiseCommands();
        });
    }
}
