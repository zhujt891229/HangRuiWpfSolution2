using HangRuiBendApp.Infrastructure.Models;
using SqlSugar;
using SQLitePCL;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 基于 SqlSugar + SQLite 的本地数据库服务。
/// </summary>
public sealed class LocalDatabase : ILocalDatabase, IDisposable
{
    /// <summary>内存中保留的最大日志条数。</summary>
    private const int MaxLogEntries = 5000;

    /// <summary>SqlSugar 数据库对象。</summary>
    private readonly SqlSugarScope _db;

    /// <summary>
    /// 创建数据库服务并初始化表结构。
    /// </summary>
    /// <param name="databasePath">数据库文件路径；为空时使用运行目录下 data/hangrui.db。</param>
    public LocalDatabase(string? databasePath = null)
    {
        DatabasePath = string.IsNullOrWhiteSpace(databasePath)
            ? Path.Combine(AppContext.BaseDirectory, "data", "hangrui.db")
            : databasePath;

        var directory = Path.GetDirectoryName(DatabasePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        Batteries_V2.Init();
        _db = new SqlSugarScope(new ConnectionConfig
        {
            ConnectionString = $"Data Source={DatabasePath}",
            DbType = DbType.Sqlite,
            IsAutoCloseConnection = true,
            InitKeyType = InitKeyType.Attribute
        });

        _db.CodeFirst.InitTables<UserEntity>();
        _db.CodeFirst.InitTables<RecipeEntity>();
        _db.CodeFirst.InitTables<OperationLogEntity>();
    }

    /// <inheritdoc />
    public string DatabasePath { get; }

    /// <inheritdoc />
    public IReadOnlyList<UserEntity> GetUsers()
    {
        return _db.Queryable<UserEntity>().OrderBy(item => item.UserName).ToList();
    }

    /// <inheritdoc />
    public void SaveUsers(IEnumerable<UserEntity> users)
    {
        var list = users.ToList();
        _db.Deleteable<UserEntity>().ExecuteCommand();
        if (list.Count > 0)
        {
            _db.Insertable(list).ExecuteCommand();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<RecipeEntity> GetRecipes()
    {
        return _db.Queryable<RecipeEntity>().OrderBy(item => item.Name).ToList();
    }

    /// <inheritdoc />
    public void SaveRecipes(IEnumerable<RecipeEntity> recipes)
    {
        var list = recipes.ToList();
        _db.Deleteable<RecipeEntity>().ExecuteCommand();
        if (list.Count > 0)
        {
            _db.Insertable(list).ExecuteCommand();
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<OperationLogEntity> GetLogs(int take)
    {
        return _db.Queryable<OperationLogEntity>()
            .OrderBy(item => item.Id, OrderByType.Desc)
            .Take(Math.Max(1, take))
            .ToList();
    }

    /// <inheritdoc />
    public void AppendLog(OperationLogEntity entry)
    {
        _db.Insertable(entry).ExecuteCommand();

        var count = _db.Queryable<OperationLogEntity>().Count();
        if (count > MaxLogEntries)
        {
            var overflow = count - MaxLogEntries;
            var oldIds = _db.Queryable<OperationLogEntity>()
                .OrderBy(item => item.Id)
                .Take(overflow)
                .Select(item => item.Id)
                .ToList();
            if (oldIds.Count > 0)
            {
                _db.Deleteable<OperationLogEntity>().In(oldIds).ExecuteCommand();
            }
        }
    }

    /// <summary>释放数据库资源。</summary>
    public void Dispose()
    {
        _db.Dispose();
    }
}
