using System.IO;
using System.Text.Json;

namespace HangRuiBendApp.Localization;

/// <summary>
/// 最小字体服务实现：读取并持久化最小字号（13 / 15），默认 13。
/// </summary>
public sealed class FontSizeService : IFontSizeService
{
    /// <summary>默认最小字号。</summary>
    public const int DefaultMinFontSize = 13;

    /// <summary>字号设置文件路径。</summary>
    private readonly string _settingsPath;

    private int _minFontSize = DefaultMinFontSize;

    /// <summary>创建服务并读取已保存的最小字号。</summary>
    /// <param name="settingsPath">字号设置文件路径；为空时使用运行目录 font-settings.json。</param>
    public FontSizeService(string? settingsPath = null)
    {
        _settingsPath = settingsPath ?? Path.Combine(AppContext.BaseDirectory, "font-settings.json");
        FontSizeOptions = new[] { 13, 15 };
        Load();
    }

    /// <inheritdoc />
    public int MinFontSize => _minFontSize;

    /// <inheritdoc />
    public IReadOnlyList<int> FontSizeOptions { get; }

    /// <inheritdoc />
    public event EventHandler? FontSizeChanged;

    /// <inheritdoc />
    public void SetMinFontSize(int size)
    {
        if (!FontSizeOptions.Contains(size) || size == _minFontSize)
        {
            return;
        }

        _minFontSize = size;
        Save();
        FontSizeChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>读取已保存的最小字号。</summary>
    private void Load()
    {
        try
        {
            if (!File.Exists(_settingsPath))
            {
                return;
            }

            var json = File.ReadAllText(_settingsPath);
            var settings = JsonSerializer.Deserialize<FontSizeSettings>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            if (settings is not null && FontSizeOptions.Contains(settings.MinFontSize))
            {
                _minFontSize = settings.MinFontSize;
            }
        }
        catch (Exception)
        {
            // 配置文件损坏时回退到默认最小字号。
        }
    }

    /// <summary>持久化最小字号。</summary>
    private void Save()
    {
        try
        {
            var directory = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(new FontSizeSettings { MinFontSize = _minFontSize },
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_settingsPath, json);
        }
        catch (Exception)
        {
            // 忽略设置写入失败，不影响当前会话使用。
        }
    }

    private sealed class FontSizeSettings
    {
        public int MinFontSize { get; set; }
    }
}
