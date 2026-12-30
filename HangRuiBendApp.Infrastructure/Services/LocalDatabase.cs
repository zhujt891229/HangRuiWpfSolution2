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
        _db.CodeFirst.InitTables<AlarmEntity>();
        _db.CodeFirst.InitTables<SchemaVersionEntity>();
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

    /// <inheritdoc />
    public int CountLogs(string? keyword, IReadOnlyList<string>? levels)
    {
        return BuildLogQuery(keyword, levels).Count();
    }

    /// <inheritdoc />
    public IReadOnlyList<OperationLogEntity> QueryLogs(
        string? keyword, IReadOnlyList<string>? levels, int pageIndex, int pageSize)
    {
        var skip = (Math.Max(1, pageIndex) - 1) * Math.Max(1, pageSize);
        var take = Math.Max(1, pageSize);
        return BuildLogQuery(keyword, levels)
            .OrderBy(item => item.Id, OrderByType.Desc)
            .Skip(skip)
            .Take(take)
            .ToList();
    }

    /// <summary>构建操作日志条件查询。</summary>
    private ISugarQueryable<OperationLogEntity> BuildLogQuery(string? keyword, IReadOnlyList<string>? levels)
    {
        var query = _db.Queryable<OperationLogEntity>();

        if (levels is { Count: > 0 })
        {
            var levelList = levels.ToList();
            query = query.Where(item => levelList.Contains(item.Level));
        }

        var text = keyword?.Trim();
        if (!string.IsNullOrWhiteSpace(text))
        {
            var value = text!;
            query = query.Where(item =>
                item.Message.Contains(value)
                || item.User.Contains(value)
                || item.Category.Contains(value)
                || item.Level.Contains(value));
        }

        return query;
    }

    /// <inheritdoc />
    public IReadOnlyList<AlarmEntity> GetAlarms()
    {
        return _db.Queryable<AlarmEntity>()
            .OrderBy(item => item.OccurredAt)
            .ToList();
    }

    /// <inheritdoc />
    public void UpsertAlarm(AlarmEntity alarm)
    {
        var existing = _db.Queryable<AlarmEntity>().First(item => item.Id == alarm.Id);
        if (existing is null)
        {
            _db.Insertable(alarm).ExecuteCommand();
        }
        else
        {
            _db.Updateable(alarm).ExecuteCommand();
        }
    }

    /// <inheritdoc />
    public void DeleteInactiveAlarms()
    {
        _db.Deleteable<AlarmEntity>().Where(item => !item.IsActive).ExecuteCommand();
    }

    /// <inheritdoc />
    public int GetSchemaVersion()
    {
        return _db.Queryable<SchemaVersionEntity>()
            .Where(item => item.Id == 1)
            .Select(item => item.Version)
            .ToList()
            .FirstOrDefault();
    }

    /// <inheritdoc />
    public void SetSchemaVersion(int version, string description)
    {
        var existing = _db.Queryable<SchemaVersionEntity>().First(item => item.Id == 1);
        if (existing is null)
        {
            _db.Insertable(new SchemaVersionEntity
            {
                Id = 1,
                Version = version,
                Description = description,
                AppliedAt = DateTime.Now
            }).ExecuteCommand();
            return;
        }

        existing.Version = version;
        existing.Description = description;
        existing.AppliedAt = DateTime.Now;
        _db.Updateable(existing).ExecuteCommand();
    }

    /// <inheritdoc />
    public void EnsureRecipeNameUniqueIndex()
    {
        var recipes = _db.Queryable<RecipeEntity>().ToList();
        var duplicates = recipes
            .GroupBy(item => string.IsNullOrWhiteSpace(item.Name) ? string.Empty : item.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .ToList();

        foreach (var group in duplicates)
        {
            var index = 2;
            foreach (var recipe in group.Skip(1))
            {
                var baseName = string.IsNullOrWhiteSpace(group.Key) ? "Unnamed Recipe" : group.Key;
                string candidate;
                do
                {
                    candidate = $"{baseName} ({index++})";
                }
                while (recipes.Any(item => !ReferenceEquals(item, recipe)
                                           && string.Equals(item.Name, candidate, StringComparison.OrdinalIgnoreCase)));

                recipe.Name = Truncate(candidate, 200);
                _db.Updateable(recipe).ExecuteCommand();
            }
        }

        _db.Ado.ExecuteCommand("CREATE UNIQUE INDEX IF NOT EXISTS IX_Recipes_Name ON Recipes(Name);");
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }

    /// <summary>释放数据库资源。</summary>
    public void Dispose()
    {
        _db.Dispose();
    }
}
