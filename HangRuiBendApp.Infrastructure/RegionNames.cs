namespace HangRuiBendApp.Infrastructure;

/// <summary>
/// Prism 区域名称常量集合，供各模块注册与导航视图时引用，避免使用魔法字符串。
/// </summary>
public static class RegionNames
{
    /// <summary>左侧导航栏区域。</summary>
    public const string Navigation = "NavigationRegion";

    /// <summary>顶部导航按钮区域。</summary>
    public const string NavigationBar = "NavigationBarRegion";

    /// <summary>主内容显示区域。</summary>
    public const string Content = "ContentRegion";
}
