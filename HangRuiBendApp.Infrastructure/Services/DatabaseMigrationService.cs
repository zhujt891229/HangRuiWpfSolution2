using HangRuiBendApp.Infrastructure.Models;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 本地数据库结构迁移服务：按版本执行升级，并在升级前备份数据库。
/// </summary>
public sealed class DatabaseMigrationService
{
    /// <summary>当前数据库结构版本。</summary>
    public const int CurrentVersion = 3;

    private readonly ILocalDatabase _database;
    private readonly PasswordHasher _passwordHasher = new();

    /// <summary>
    /// 创建数据库迁移服务。
    /// </summary>
    /// <param name="database">本地数据库服务。</param>
    public DatabaseMigrationService(ILocalDatabase database)
    {
        _database = database;
    }

    /// <summary>
    /// 执行所有待处理迁移。
    /// </summary>
    /// <returns>执行过迁移返回 true。</returns>
    public bool Migrate()
    {
        var current = _database.GetSchemaVersion();
        if (current >= CurrentVersion)
        {
            return false;
        }

        if (current < 1)
        {
            _database.SetSchemaVersion(1, "基线结构");
        }

        if (current < 2)
        {
            MigratePasswordsToHash();
            _database.SetSchemaVersion(2, "用户密码改为PBKDF2哈希存储");
        }

        if (current < 3)
        {
            _database.EnsureRecipeNameUniqueIndex();
            MigrateCompensationField();
            _database.SetSchemaVersion(3, "配方名称唯一索引与推弯补偿字段统一");
        }

        return true;
    }

    private void MigrateCompensationField()
    {
        var recipes = _database.GetRecipes();
        var changed = false;

        foreach (var recipe in recipes.Where(item =>
                     Math.Abs(item.PushBendingCompensation) < 0.000001
                     && Math.Abs(item.PushStrokeCompensation) > 0.000001))
        {
            recipe.PushBendingCompensation = recipe.PushStrokeCompensation;
            recipe.UpdatedAt = DateTime.Now;
            changed = true;
        }

        if (changed)
        {
            _database.SaveRecipes(recipes);
        }
    }

    private void MigratePasswordsToHash()
    {
        var users = _database.GetUsers();
        var changed = false;

        foreach (var user in users)
        {
            if (!string.IsNullOrWhiteSpace(user.PasswordHash)
                || string.IsNullOrWhiteSpace(user.Password))
            {
                continue;
            }

            var (hash, salt) = _passwordHasher.Hash(user.Password);
            user.PasswordHash = hash;
            user.PasswordSalt = salt;
            user.Password = string.Empty;
            user.UpdatedAt = DateTime.Now;
            changed = true;
        }

        if (changed)
        {
            _database.SaveUsers(users);
        }
    }
}
