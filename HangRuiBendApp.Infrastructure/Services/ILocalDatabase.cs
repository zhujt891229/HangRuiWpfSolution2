using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 本地 SQLite 数据库服务：统一保存用户、配方和操作日志。
/// </summary>
public interface ILocalDatabase
{
    /// <summary>数据库文件路径。</summary>
    string DatabasePath { get; }

    /// <summary>读取全部用户。</summary>
    IReadOnlyList<UserEntity> GetUsers();

    /// <summary>覆盖保存全部用户。</summary>
    /// <param name="users">用户实体集合。</param>
    void SaveUsers(IEnumerable<UserEntity> users);

    /// <summary>读取全部配方。</summary>
    IReadOnlyList<RecipeEntity> GetRecipes();

    /// <summary>覆盖保存全部配方。</summary>
    /// <param name="recipes">配方实体集合。</param>
    void SaveRecipes(IEnumerable<RecipeEntity> recipes);

    /// <summary>读取最近的操作日志，最新在前。</summary>
    /// <param name="take">最多读取条数。</param>
    IReadOnlyList<OperationLogEntity> GetLogs(int take);

    /// <summary>追加一条操作日志。</summary>
    /// <param name="entry">日志实体。</param>
    void AppendLog(OperationLogEntity entry);

    /// <summary>统计满足条件的操作日志条数。</summary>
    /// <param name="keyword">关键字，匹配正文、用户、分类、级别；为空不过滤。</param>
    /// <param name="levels">级别候选集合；为空或 null 表示不过滤。</param>
    int CountLogs(string? keyword, IReadOnlyList<string>? levels);

    /// <summary>按条件分页查询操作日志，最新在前。</summary>
    /// <param name="keyword">关键字，匹配正文、用户、分类、级别；为空不过滤。</param>
    /// <param name="levels">级别候选集合；为空或 null 表示不过滤。</param>
    /// <param name="pageIndex">页码，从 1 开始。</param>
    /// <param name="pageSize">每页条数。</param>
    IReadOnlyList<OperationLogEntity> QueryLogs(
        string? keyword, IReadOnlyList<string>? levels, int pageIndex, int pageSize);

    /// <summary>读取全部报警历史，按发生时间升序。</summary>
    IReadOnlyList<AlarmEntity> GetAlarms();

    /// <summary>新增或更新一条报警记录（按 Id 幂等）。</summary>
    /// <param name="alarm">报警实体。</param>
    void UpsertAlarm(AlarmEntity alarm);

    /// <summary>删除已恢复（非活动）的报警历史记录。</summary>
    void DeleteInactiveAlarms();

    /// <summary>读取数据库结构版本。</summary>
    /// <returns>当前版本；无记录返回 0。</returns>
    int GetSchemaVersion();

    /// <summary>写入数据库结构版本。</summary>
    /// <param name="version">版本号。</param>
    /// <param name="description">升级说明。</param>
    void SetSchemaVersion(int version, string description);

    /// <summary>确保配方名称唯一索引存在，并修复历史重复名称。</summary>
    void EnsureRecipeNameUniqueIndex();
}
