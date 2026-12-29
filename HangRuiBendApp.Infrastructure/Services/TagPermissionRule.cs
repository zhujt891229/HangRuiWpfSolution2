using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 点位写权限规则：把一个逻辑点位映射到执行该写操作所需权限。
/// </summary>
public sealed class TagPermissionRule
{
    /// <summary>默认规则：普通写操作需要 WriteParameter。</summary>
    public static readonly TagPermissionRule Default = new()
    {
        TagName = "Any Point",
        RequiredPermission = Permission.WriteParameter,
        RequiresConfirmation = false
    };

    /// <summary>逻辑点位名称。</summary>
    public string TagName { get; init; } = string.Empty;

    /// <summary>写入该点位所需权限。</summary>
    public Permission RequiredPermission { get; init; } = Permission.WriteParameter;

    /// <summary>写入前是否需要二次确认。</summary>
    public bool RequiresConfirmation { get; init; }
}
