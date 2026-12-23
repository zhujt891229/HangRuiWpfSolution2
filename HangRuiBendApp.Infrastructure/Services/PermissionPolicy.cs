using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 统一权限策略：集中定义角色、页面访问与命令权限规则。
/// </summary>
public static class PermissionPolicy
{
    /// <summary>判断角色是否可访问指定页面。</summary>
    /// <param name="role">当前角色；未登录传 null。</param>
    /// <param name="viewName">页面名称。</param>
    /// <returns>允许访问返回 true。</returns>
    public static bool CanAccessView(UserRole? role, string viewName)
    {
        if (role is null || string.IsNullOrWhiteSpace(viewName))
        {
            return false;
        }

        if (Contains(viewName, "User", "Settings"))
        {
            return role == UserRole.Administrator;
        }

        if (Contains(viewName, "Recipe", "Log"))
        {
            return role is UserRole.Engineer or UserRole.Administrator;
        }

        return role != UserRole.Operator || IsOperatorView(viewName);
    }

    /// <summary>判断角色是否可看到指定导航项。</summary>
    /// <param name="role">当前角色；未登录传 null。</param>
    /// <param name="viewName">页面名称。</param>
    /// <returns>允许显示返回 true；未登录时全部显示。</returns>
    public static bool CanSeeNavigationItem(UserRole? role, string viewName)
    {
        return role is null || CanAccessView(role.Value, viewName);
    }

    /// <summary>判断是否可管理用户。</summary>
    public static bool CanManageUsers(UserRole? role) => role == UserRole.Administrator;

    /// <summary>判断是否可管理系统设置。</summary>
    public static bool CanManageSettings(UserRole? role) => role == UserRole.Administrator;

    /// <summary>判断是否可管理配方。</summary>
    public static bool CanManageRecipes(UserRole? role) => role is UserRole.Engineer or UserRole.Administrator;

    /// <summary>判断是否可导出报表。</summary>
    public static bool CanExportReport(UserRole? role) => role is UserRole.Engineer or UserRole.Administrator;

    /// <summary>判断是否可查看日志管理。</summary>
    public static bool CanViewLogs(UserRole? role) => role is UserRole.Engineer or UserRole.Administrator;

    private static bool IsOperatorView(string viewName)
    {
        return Contains(
            viewName,
            "MachineDashboard",
            "ProductionFlow",
            "ProcessParameters",
            "BendSimulation",
            "ManualControl",
            "AlarmList",
            "AlarmCenter",
            "AlarmStatistics",
            "IoMonitor",
            "AxisMonitor",
            "SubsystemMonitor",
            "TrendViewer",
            "PowerMonitor",
            "ReportCenter",
            "CommunicationDiagnostics");
    }

    private static bool Contains(string viewName, params string[] keywords)
    {
        return keywords.Any(keyword => viewName.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }
}
