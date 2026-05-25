using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Bot;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 从 Hook API 拉取群列表，供后台绑定（无需先收到消息）。
/// </summary>
public sealed class HookContactDirectorySync(
    IHttpClientFactory httpClientFactory,
    BotSettingsStore botSettings,
    ILogBroadcaster logBroadcaster,
    ILogger<HookContactDirectorySync> logger)
{
    public async Task<int> SyncChatRoomsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var client = httpClientFactory.CreateClient("HookApi");

            var body = await PostBodyAsync(client, "api/get_chatroom_list", "{}", cancellationToken) ?? "";
            var rooms = ParseChatRooms(body);
            if (rooms.Count == 0)
            {
                await TryPostAsync(client, "api/update_all_friend", "{}", cancellationToken);
                body = await PostBodyAsync(client, "api/get_frien_lists", "{}", cancellationToken) ?? "";
                rooms = ParseChatRooms(body);
            }

            if (string.IsNullOrWhiteSpace(body))
            {
                Publish("同步群列表失败：Hook API 无响应", "WARN");
                return 0;
            }

            if (rooms.Count == 0)
            {
                Publish("同步群列表：未解析到 @chatroom（请确认 Hook 在线且已登录微信）", "WARN");
                return 0;
            }

            botSettings.ImportChatRooms(rooms);
            Publish($"已从微信同步 {rooms.Count} 个群到「最近群」列表，可在首页下拉选择并绑定", "INFO");
            return rooms.Count;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "SyncChatRooms failed");
            Publish($"同步群列表失败：{ex.Message}", "WARN");
            return 0;
        }
    }

    private static List<(string Id, string Name)> ParseChatRooms(string json)
    {
        var result = new List<(string Id, string Name)>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
                CollectFromArray(data, result);
            else if (root.ValueKind == JsonValueKind.Array)
                CollectFromArray(root, result);
        }
        catch
        {
            // ignore
        }

        return result
            .GroupBy(r => r.Id, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void CollectFromArray(JsonElement array, List<(string Id, string Name)> result)
    {
        foreach (var item in array.EnumerateArray())
        {
            var id = ReadUserName(item);
            if (string.IsNullOrEmpty(id) && item.TryGetProperty("contact", out var contact))
                id = ReadUserName(contact);

            if (string.IsNullOrEmpty(id) || !id.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase))
                continue;

            var name = ReadNick(item) ?? ReadNick(item.GetProperty("contact")) ?? id;
            result.Add((id, name));
        }
    }

    private static string? ReadUserName(JsonElement el)
    {
        if (el.TryGetProperty("username", out var u) && u.ValueKind == JsonValueKind.String)
            return u.GetString();
        if (el.TryGetProperty("userName", out var un))
        {
            if (un.ValueKind == JsonValueKind.String) return un.GetString();
            if (un.TryGetProperty("String", out var s)) return s.GetString();
        }
        return null;
    }

    private static string? ReadNick(JsonElement el)
    {
        if (el.TryGetProperty("nick_name", out var nnSnake) && nnSnake.ValueKind == JsonValueKind.String)
            return nnSnake.GetString();
        if (el.TryGetProperty("nickName", out var nn))
        {
            if (nn.ValueKind == JsonValueKind.String) return nn.GetString();
            if (nn.TryGetProperty("String", out var s)) return s.GetString();
        }
        return null;
    }

    private async Task TryPostAsync(HttpClient client, string path, string json, CancellationToken ct)
    {
        try
        {
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var resp = await client.PostAsync(path, content, ct);
            logger.LogDebug("{Path} => {Status}", path, resp.StatusCode);
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "{Path} failed", path);
        }
    }

    private static async Task<string?> PostBodyAsync(HttpClient client, string path, string json, CancellationToken ct)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var resp = await client.PostAsync(path, content, ct);
        return await resp.Content.ReadAsStringAsync(ct);
    }

    private void Publish(string message, string level) =>
        logBroadcaster.Publish(new LogEntry(DateTimeOffset.UtcNow, LogCategory.System, level, message, null));
}
