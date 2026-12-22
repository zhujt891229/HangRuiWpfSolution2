using System.Security.Cryptography;

namespace HangRuiBendApp.Infrastructure.Services;

/// <summary>
/// 基于 PBKDF2 的密码哈希工具：数据库只保存哈希与盐，不保存明文密码。
/// </summary>
public sealed class PasswordHasher
{
    /// <summary>PBKDF2 迭代次数。</summary>
    private const int IterationCount = 10000;

    /// <summary>生成密码哈希与盐。</summary>
    /// <param name="password">明文密码。</param>
    /// <returns>哈希和盐的 Base64 字符串。</returns>
    public (string Hash, string Salt) Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        var salt = RandomNumberGenerator.GetBytes(32);
        var hash = Derive(password, salt, IterationCount);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    /// <summary>校验明文密码是否与哈希匹配。</summary>
    /// <param name="password">明文密码。</param>
    /// <param name="hash">Base64 哈希。</param>
    /// <param name="salt">Base64 盐。</param>
    /// <returns>匹配返回 true。</returns>
    public bool Verify(string password, string hash, string salt)
    {
        if (string.IsNullOrEmpty(password)
            || string.IsNullOrWhiteSpace(hash)
            || string.IsNullOrWhiteSpace(salt))
        {
            return false;
        }

        try
        {
            var saltBytes = Convert.FromBase64String(salt);
            var expected = Convert.FromBase64String(hash);
            var actual = Derive(password, saltBytes, IterationCount);
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static byte[] Derive(string password, byte[] salt, int iterations)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            System.Text.Encoding.UTF8.GetBytes(password),
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            32);
    }
}
