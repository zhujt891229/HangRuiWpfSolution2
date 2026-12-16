using Prism.Mvvm;

namespace HangRuiBendApp.Modules.Bending.ViewModels;

/// <summary>
/// 导航项：描述一个可跳转的功能页面及其展示信息。
/// </summary>
public sealed class NavigationItem : BindableBase
{
    /// <summary>是否处于选中状态。</summary>
    private bool _isSelected;

    /// <summary>
    /// 创建导航项。
    /// </summary>
    /// <param name="title">显示标题。</param>
    /// <param name="description">功能描述。</param>
    /// <param name="viewName">目标视图名称。</param>
    /// <param name="icon">图标文字。</param>
    public NavigationItem(string title, string description, string viewName, string icon)
    {
        Title = title;
        Description = description;
        ViewName = viewName;
        Icon = icon;
    }

    /// <summary>显示标题。</summary>
    public string Title { get; }

    /// <summary>功能描述。</summary>
    public string Description { get; }

    /// <summary>目标视图名称（导航键）。</summary>
    public string ViewName { get; }

    /// <summary>图标文字。</summary>
    public string Icon { get; }

    /// <summary>是否处于选中状态。</summary>
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}
