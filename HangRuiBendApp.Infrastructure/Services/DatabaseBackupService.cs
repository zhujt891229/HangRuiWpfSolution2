using System.Text.RegularExpressions;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 本地数据库备份服务：在结构升级或启动基线检查前复制数据库文件。
/// </summary>
public sealed class DatabaseBackupService
{
    /// <summary>
    /// 备份数据库文件，并返回备份文件路径。
    /// </summary>
    /// <param name="databasePath">数据库文件路径。</param>
    /// <param name="reason">备份原因，用于文件名区分。</param>
    /// <returns>备份文件路径；数据库不存在时返回空字符串。</returns>
    public string Backup(string databasePath, string reason = "manual")
    {
        if (string.IsNullOrWhiteSpace(databasePath) || !File.Exists(databasePath))
        {
            return string.Empty;
        }

        var directory = Path.GetDirectoryName(databasePath) ?? AppContext.BaseDirectory;
        var backupDirectory = Path.Combine(directory, "backups");
        Directory.CreateDirectory(backupDirectory);

        var safeReason = Sanitize(reason);
        var name = Path.GetFileNameWithoutExtension(databasePath);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var path = Path.Combine(backupDirectory, $"{name}-{safeReason}-{stamp}.db.bak");

        File.Copy(databasePath, path, true);
        return path;
    }

    /// <summary>
    /// 每天仅备份一次数据库，避免每次启动都生成重复备份。
    /// </summary>
    /// <param name="databasePath">数据库文件路径。</param>
    /// <param name="reason">备份原因。</param>
    /// <returns>本次生成的备份路径；无需备份时返回空字符串。</returns>
    public string BackupOncePerDay(string databasePath, string reason = "startup")
    {
        if (string.IsNullOrWhiteSpace(databasePath) || !File.Exists(databasePath))
        {
            return string.Empty;
        }

        var directory = Path.GetDirectoryName(databasePath) ?? AppContext.BaseDirectory;
        var backupDirectory = Path.Combine(directory, "backups");
        Directory.CreateDirectory(backupDirectory);

        var safeReason = Sanitize(reason);
        var markerPath = Path.Combine(
            backupDirectory,
            $"{Path.GetFileNameWithoutExtension(databasePath)}-{safeReason}-{DateTime.Today:yyyyMMdd}.done");

        if (File.Exists(markerPath))
        {
            return string.Empty;
        }

        var backupPath = Backup(databasePath, safeReason);
        if (!string.IsNullOrWhiteSpace(backupPath))
        {
            File.WriteAllText(markerPath, backupPath);
        }

        return backupPath;
    }

    private static string Sanitize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "backup";
        }

        var sanitized = Regex.Replace(value.Trim(), "[^a-zA-Z0-9\\-_一-龥]", "_");
        return string.IsNullOrWhiteSpace(sanitized) ? "backup" : sanitized;
    }
}
