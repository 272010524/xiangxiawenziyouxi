using System.Text;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 读写 WechatTools config.ini（%AppData%/WechatTools，Hook 运行时实际生效配置）。
/// </summary>
public static class WechatToolsIniFile
{
    public static Dictionary<string, string> Read(string path)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path))
            return result;

        foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('[') || trimmed.StartsWith(';') || trimmed.StartsWith('#'))
                continue;

            var eq = trimmed.IndexOf('=');
            if (eq <= 0) continue;

            var key = trimmed[..eq].Trim();
            var value = trimmed[(eq + 1)..].Trim();
            result[key] = value;
        }

        return result;
    }

    public static void Write(string path, IReadOnlyDictionary<string, string> values)
    {
        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var sb = new StringBuilder();
        sb.AppendLine("[config]");
        foreach (var kv in values.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
            sb.AppendLine($"{kv.Key} = {kv.Value}");

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
    }

    public static string GetDefaultPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "WechatTools", "config.ini");
    }
}
