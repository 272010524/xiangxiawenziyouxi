using System.Text.Json;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Infrastructure.Hosting;

public static class DoctorStatusReader
{
    public static string ReadSummary(DataPaths paths, DateTimeOffset now)
    {
        var file = Path.Combine(paths.DataRoot, "runtime", "doctor-last-run.json");
        if (!File.Exists(file))
            return "尚未运行 Doctor check";

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            var root = doc.RootElement;
            var status = root.TryGetProperty("status", out var st) ? st.GetString() ?? "unknown" : "unknown";
            var when = root.TryGetProperty("lastRunAt", out var tm) ? tm.GetString() : null;
            var failed = root.TryGetProperty("failedChecks", out var fc) && fc.ValueKind == JsonValueKind.Array
                ? string.Join(",", fc.EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrWhiteSpace(x)))
                : "";
            if (!DateTimeOffset.TryParse(when, out var at))
                return $"Doctor 最近状态：{status}";
            var agoMinutes = Math.Max(0, (int)(now - at).TotalMinutes);
            return string.IsNullOrWhiteSpace(failed)
                ? $"Doctor 最近状态：{status}（{agoMinutes} 分钟前）"
                : $"Doctor 最近状态：{status}（{agoMinutes} 分钟前，失败项:{failed}）";
        }
        catch
        {
            return "Doctor 状态文件损坏";
        }
    }
}
