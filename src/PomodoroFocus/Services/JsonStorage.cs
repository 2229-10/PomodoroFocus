using System.Text.Json;
using PomodoroFocus.Models;

namespace PomodoroFocus.Services;

/// <summary>负责应用数据的 JSON 持久化，数据位于 %LOCALAPPDATA%\PomodoroFocus。</summary>
public sealed class JsonStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _dataFile;
    private readonly string _dataDir;

    public JsonStorage()
    {
        _dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PomodoroFocus");
        _dataFile = Path.Combine(_dataDir, "data.json");
        Directory.CreateDirectory(_dataDir);
    }

    public string DataDirectory => _dataDir;

    public string DataFile => _dataFile;

    public AppData Load()
    {
        try
        {
            if (File.Exists(_dataFile))
            {
                var json = File.ReadAllText(_dataFile);
                var data = JsonSerializer.Deserialize<AppData>(json, JsonOptions);
                if (data is not null)
                {
                    return data;
                }
            }
        }
        catch
        {
            // 数据损坏时备份后重建，避免应用无法启动
            try
            {
                if (File.Exists(_dataFile))
                {
                    File.Copy(_dataFile, _dataFile + $".broken-{DateTime.Now:yyyyMMddHHmmss}", true);
                }
            }
            catch { /* 忽略备份失败 */ }
        }

        return new AppData();
    }

    public void Save(AppData data)
    {
        var tmp = _dataFile + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(data, JsonOptions));
        if (File.Exists(_dataFile))
        {
            File.Replace(tmp, _dataFile, destinationBackupFileName: null);
        }
        else
        {
            File.Move(tmp, _dataFile);
        }
    }

    /// <summary>导出数据到指定路径，返回是否成功。</summary>
    public bool ExportTo(string targetFile, AppData data)
    {
        try
        {
            File.WriteAllText(targetFile, JsonSerializer.Serialize(data, JsonOptions));
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>从指定路径导入数据，返回加载结果；失败返回 null。</summary>
    public AppData? ImportFrom(string sourceFile)
    {
        try
        {
            var json = File.ReadAllText(sourceFile);
            return JsonSerializer.Deserialize<AppData>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }
}
