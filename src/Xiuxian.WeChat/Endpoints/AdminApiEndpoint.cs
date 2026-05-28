using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Bot;
using Xiuxian.Infrastructure.Hosting;
using Xiuxian.Infrastructure.Paths;
using Xiuxian.Game.Abstractions.Pipeline;

namespace Xiuxian.WeChat.Endpoints;

public static class AdminApiEndpoint
{
    public const string RoutePrefix = "/api/admin";

    public static void MapAdminApi(this IEndpointRouteBuilder routes)
    {
        var g = routes.MapGroup(RoutePrefix);

        g.MapGet("/overview", GetOverviewAsync);
        g.MapGet("/members", ListMembersAsync);
        g.MapGet("/members/{wxId}", GetMemberAsync);
        g.MapPost("/members/{wxId}/gm", SetGmAsync);
        g.MapPost("/members/{wxId}/level", SetLevelAsync);
        g.MapPost("/members/{wxId}/grant-item", GrantItemAsync);
        g.MapPost("/members/{wxId}/grant-all-items", GrantAllItemsAsync);
        g.MapPut("/members/{wxId}/profile", UpdateProfileAsync);
        g.MapGet("/items", ListItemsAsync);
        g.MapGet("/bot-settings", GetBotSettingsAsync);
        g.MapPost("/bot-settings/bind", BindGroupAsync);
        g.MapPost("/bot-settings/unbind", UnbindGroupAsync);
        g.MapPost("/bot-settings/unbind-all", UnbindAllAsync);
        g.MapPost("/bot-settings/switch", SwitchGroupAsync);
        g.MapPost("/bot-settings/sync-chatrooms", SyncChatRoomsAsync);
        g.MapGet("/config/files", ListConfigFiles);
        g.MapGet("/config/{fileName}", GetConfigFileAsync);
        g.MapPut("/config/{fileName}", SaveConfigFileAsync);
        g.MapPost("/config/reload", ReloadConfigAsync);
        g.MapPost("/data/clear", ClearAllDataAsync);
    }

    private static IResult ListConfigFiles(
        IGameConfigEditorService editor,
        IGameConfigTypedEditorService typed)
    {
        var typedMap = typed.ListConfigFiles().ToDictionary(
            x => x.FileName,
            x => x,
            StringComparer.OrdinalIgnoreCase);

        var dtos = editor.ListEditableJsonFiles()
            .Select(f =>
            {
                if (typedMap.TryGetValue(f, out var item))
                {
                    return new ConfigFileDto(f, item.DisplayName, item.SupportsVisualEditor);
                }

                return new ConfigFileDto(f, f, false);
            })
            .ToList();

        return Results.Json(dtos);
    }

    private static async Task<IResult> GetConfigFileAsync(
        string fileName,
        IGameConfigEditorService editor,
        CancellationToken ct)
    {
        var (ok, content, message) = await editor.ReadJsonAsync(fileName, ct);
        if (!ok || content is null)
        {
            return Results.Json(new ApiResultDto(false, message), statusCode: StatusCodes.Status400BadRequest);
        }

        try
        {
            var body = JsonSerializer.Deserialize<JsonElement>(content);
            return Results.Json(new { fileName, body, message });
        }
        catch (JsonException ex)
        {
            return Results.Json(
                new ApiResultDto(false, $"JSON 解析失败：{ex.Message}"),
                statusCode: StatusCodes.Status400BadRequest);
        }
    }

    private static async Task<IResult> SaveConfigFileAsync(
        string fileName,
        [FromBody] JsonElement body,
        IGameConfigEditorService editor,
        GameConfigStore store,
        CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(
            body,
            new JsonSerializerOptions { WriteIndented = true });

        var (ok, message) = await editor.SaveJsonAsync(fileName, json, ct);
        if (!ok)
        {
            return Results.Json(new ApiResultDto(false, message));
        }

        await store.ReloadAsync(ct);
        return Results.Json(new ApiResultDto(true, $"{message} · 已热重载内存配置"));
    }

    private static async Task<IResult> GetOverviewAsync(
        IPlayerAdminService admin,
        ConnectionState connection,
        IHookPipelineDiagnostics diagnostics,
        GameConfigStore configStore,
        BotSettingsStore botSettings,
        DataPaths paths,
        CancellationToken ct)
    {
        var count = await admin.CountPlayersAsync(ct);
        var bound = botSettings.GetBoundChatRooms();
        var summary = bound.Count == 0
            ? "未绑定（绑定前仅记录日志，不响应游戏指令）"
            : $"已绑定 {bound.Count} 个群（多群互通、数据共享）";

        var (status, label) = MapHookStatus(connection.Status);
        var snapshot = diagnostics.Snapshot();
        var commandsJsonPath = Path.Combine(paths.GameConfigDir, "commands.json");
        var commandCount = TryReadCommandCount(commandsJsonPath);
        var version = File.Exists(Path.Combine(paths.ExeDirectory, "VERSION"))
            ? File.ReadAllText(Path.Combine(paths.ExeDirectory, "VERSION")).Trim()
            : "unknown";
        var started = System.Diagnostics.Process.GetCurrentProcess().StartTime.ToString("yyyy-MM-dd HH:mm:ss");
        var doctorSummary = DoctorStatusReader.ReadSummary(paths, DateTimeOffset.UtcNow);
        var dto = new AdminOverviewDto(
            count,
            bound.Count,
            summary,
            paths.DatabaseFile,
            botSettings.SettingsFilePath,
            status,
            label,
            connection.TotalCallbacks,
            connection.LastCallbackAt?.ToLocalTime().ToString("HH:mm:ss"),
            connection.TcpEndpoint,
            connection.TcpListening,
            version,
            started,
            connection.LastCallbackAt?.ToLocalTime().ToString("HH:mm:ss"),
            snapshot.LastSuccessAt?.ToLocalTime().ToString("HH:mm:ss"),
            snapshot.LastFailureAt?.ToLocalTime().ToString("HH:mm:ss"),
            snapshot.ConsecutiveFailures,
            snapshot.ConsecutiveFailures > 0 ? $"degraded:{snapshot.LastFailureStage}" : "ok",
            (configStore.Commands?.Commands?.Count ?? 0) > 0 ? "loaded" : "not_loaded",
            commandCount,
            doctorSummary);

        return Results.Json(dto);
    }

    private static async Task<IResult> ListMembersAsync(
        [FromQuery] int page,
        [FromQuery] int pageSize,
        [FromQuery] string? search,
        [FromQuery] string? sortBy,
        [FromQuery] bool sortDesc,
        IPlayerAdminService admin,
        CancellationToken ct)
    {
        var query = new PagedMembersQuery(
            page <= 0 ? 1 : page,
            pageSize <= 0 ? 20 : pageSize,
            search,
            sortBy,
            sortDesc);

        var result = await admin.ListMembersPagedAsync(query, ct);
        return Results.Json(result);
    }

    private static async Task<IResult> GetMemberAsync(
        string wxId,
        IPlayerAdminService admin,
        CancellationToken ct)
    {
        var member = await admin.GetMemberAsync(wxId, ct);
        return member is null ? Results.NotFound() : Results.Json(member);
    }

    private static async Task<IResult> SetGmAsync(
        string wxId,
        [FromBody] SetGmRequest body,
        IPlayerAdminService admin,
        CancellationToken ct)
    {
        var (ok, message) = await admin.SetGmAsync(wxId, body.IsGm, ct);
        return Results.Json(new ApiResultDto(ok, message));
    }

    private static async Task<IResult> SetLevelAsync(
        string wxId,
        [FromBody] SetLevelRequest body,
        IPlayerAdminService admin,
        CancellationToken ct)
    {
        var (ok, message) = await admin.SetLevelAsync(wxId, body.Level, ct);
        return Results.Json(new ApiResultDto(ok, message));
    }

    private static async Task<IResult> GrantItemAsync(
        string wxId,
        [FromBody] GrantItemRequest body,
        IPlayerAdminService admin,
        CancellationToken ct)
    {
        var (ok, message) = await admin.GrantItemAsync(wxId, body.ItemKey, body.Count, ct);
        return Results.Json(new ApiResultDto(ok, message));
    }

    private static async Task<IResult> GrantAllItemsAsync(
        string wxId,
        [FromBody] GrantAllItemsRequest body,
        IPlayerAdminService admin,
        CancellationToken ct)
    {
        var (ok, message) = await admin.GrantAllItemsAsync(wxId, body.CountEach, ct);
        return Results.Json(new ApiResultDto(ok, message));
    }

    private static async Task<IResult> UpdateProfileAsync(
        string wxId,
        [FromBody] PlayerProfileEditDto body,
        IPlayerAdminService admin,
        CancellationToken ct)
    {
        if (!string.Equals(body.WxId, wxId, StringComparison.OrdinalIgnoreCase))
        {
            return Results.Json(new ApiResultDto(false, "WxId 与路径不一致"));
        }

        var (ok, message) = await admin.UpdateProfileAsync(body, ct);
        return Results.Json(new ApiResultDto(ok, message));
    }

    private static IResult ListItemsAsync(IPlayerAdminService admin)
    {
        var items = admin.GetAllItemDefinitions()
            .Select(i => new ItemDefinitionDto(i.Key, i.Name))
            .ToList();
        return Results.Json(items);
    }

    private static IResult GetBotSettingsAsync(BotSettingsStore botSettings)
    {
        var bound = botSettings.GetBoundChatRooms();
        var recent = botSettings.GetRecentChatRooms();
        var summary = bound.Count == 0
            ? "未绑定（绑定前仅记录日志，不响应游戏指令）"
            : string.Join("；", bound.Select(b => $"{b.Name} ({b.Id})"));

        return Results.Json(new BotSettingsDto(
            botSettings.SettingsFilePath,
            bound.Select(b => new BoundGroupDto(b.Id, b.Name)).ToList(),
            recent.Select(r => new RecentGroupDto(r.Id, r.Name)).ToList(),
            summary));
    }

    private static IResult BindGroupAsync(
        [FromBody] BindGroupRequest body,
        BotSettingsStore botSettings)
    {
        if (string.IsNullOrWhiteSpace(body.ChatRoomId))
        {
            return Results.Json(new ApiResultDto(false, "群 ID 不能为空"));
        }

        botSettings.BindGroup(body.ChatRoomId.Trim(), body.DisplayName);
        return Results.Json(new ApiResultDto(true, "已添加绑定"));
    }

    private static IResult UnbindGroupAsync(
        [FromBody] BindGroupRequest body,
        BotSettingsStore botSettings)
    {
        if (string.IsNullOrWhiteSpace(body.ChatRoomId))
        {
            return Results.Json(new ApiResultDto(false, "群 ID 不能为空"));
        }

        botSettings.UnbindGroup(body.ChatRoomId.Trim());
        return Results.Json(new ApiResultDto(true, "已解除绑定"));
    }

    private static IResult UnbindAllAsync(BotSettingsStore botSettings)
    {
        botSettings.UnbindAll();
        return Results.Json(new ApiResultDto(true, "已清空全部绑定"));
    }

    private static IResult SwitchGroupAsync(
        [FromBody] SwitchGroupRequest body,
        BotSettingsStore botSettings)
    {
        if (string.IsNullOrWhiteSpace(body.OldChatRoomId) ||
            string.IsNullOrWhiteSpace(body.NewChatRoomId))
        {
            return Results.Json(new ApiResultDto(false, "原群与新群 ID 均不能为空"));
        }

        var (ok, message) = botSettings.ReplaceBoundGroup(
            body.OldChatRoomId.Trim(),
            body.NewChatRoomId.Trim(),
            body.NewDisplayName);

        return Results.Json(new ApiResultDto(ok, message));
    }

    private static async Task<IResult> SyncChatRoomsAsync(
        HttpContext http,
        CancellationToken ct)
    {
        var sync = http.RequestServices.GetRequiredService<HookContactDirectorySync>();
        var count = await sync.SyncChatRoomsAsync(ct);
        return count > 0
            ? Results.Json(new ApiResultDto(true, $"已同步 {count} 个群"))
            : Results.Json(new ApiResultDto(false, "未同步到群，请确认 Hook 在线"));
    }

    private static async Task<IResult> ReloadConfigAsync(
        GameConfigStore store,
        CancellationToken ct)
    {
        await store.ReloadAsync(ct);
        return Results.Json(new ApiResultDto(true, "玩法配置已重载"));
    }

    private static async Task<IResult> ClearAllDataAsync(
        IPlayerAdminService admin,
        CancellationToken ct)
    {
        var (ok, message) = await admin.ClearAllGameDataAsync(ct);
        return Results.Json(new ApiResultDto(ok, message));
    }

    private static (string Status, string Label) MapHookStatus(HookConnectionStatus status) =>
        status switch
        {
            HookConnectionStatus.FullyConnected => ("connected", "已连接"),
            HookConnectionStatus.HookApiOnline => ("hook_online", "Hook API 在线"),
            HookConnectionStatus.CallbackReady => ("callback_ready", "回调就绪"),
            HookConnectionStatus.Disconnected => ("disconnected", "已断开"),
            _ => ("unknown", "检测中"),
        };

    private static int TryReadCommandCount(string path)
    {
        if (!File.Exists(path)) return -1;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            return doc.RootElement.GetProperty("commands").GetArrayLength();
        }
        catch
        {
            return -1;
        }
    }

    private sealed record SetGmRequest(bool IsGm);
    private sealed record SetLevelRequest(int Level);
    private sealed record GrantItemRequest(string ItemKey, int Count);
    private sealed record GrantAllItemsRequest(int CountEach);
    private sealed record BindGroupRequest(string ChatRoomId, string? DisplayName);
    private sealed record SwitchGroupRequest(
        string OldChatRoomId,
        string NewChatRoomId,
        string? NewDisplayName);
}
