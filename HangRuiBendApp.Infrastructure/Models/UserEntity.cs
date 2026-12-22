using SqlSugar;

namespace HangRuiBendApp.Infrastructure.Models;

/// <summary>
/// 用户账户数据库实体。
/// </summary>
[SugarTable("Users")]
public sealed class UserEntity
{
    /// <summary>登录名，主键。</summary>
    [SugarColumn(IsPrimaryKey = true, Length = 100)]
    public string UserName { get; set; } = string.Empty;

    /// <summary>显示名称。</summary>
    [SugarColumn(Length = 100)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>旧版明文密码；迁移完成后为空，仅兼容旧数据。</summary>
    [SugarColumn(Length = 200)]
    public string Password { get; set; } = string.Empty;

    /// <summary>PBKDF2 密码哈希。</summary>
    [SugarColumn(Length = 200)]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>PBKDF2 盐。</summary>
    [SugarColumn(Length = 200)]
    public string PasswordSalt { get; set; } = string.Empty;

    /// <summary>角色名称。</summary>
    [SugarColumn(Length = 50)]
    public string Role { get; set; } = "Operator";

    /// <summary>是否启用。</summary>
    public bool IsEnabled { get; set; } = true;

    /// <summary>最近更新时间。</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
