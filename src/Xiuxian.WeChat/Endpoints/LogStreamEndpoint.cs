using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Logging;

namespace Xiuxian.WeChat.Endpoints;

public static class LogStreamEndpoint
{
    public const string DefaultPath = "/api/logs/stream";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static void MapLogStream(this IEndpointRouteBuilder routes, string path = DefaultPath)
    {
        routes.MapGet(path, HandleStreamAsync);
    }

    private static async Task HandleStreamAsync(
        HttpContext http,
        ILogBroadcaster broadcaster,
        CancellationToken cancellationToken)
    {
        http.Response.Headers.CacheControl = "no-cache";
        http.Response.Headers.Connection = "keep-alive";
        http.Response.ContentType = "text/event-stream; charset=utf-8";

        var snapshot = broadcaster is ChannelLogBroadcaster channel
            ? channel.GetRecentSnapshot(maxEntries: 500)
            : Array.Empty<LogEntry>();

        await WriteEventAsync(http, "snapshot", snapshot.Count, cancellationToken);
        foreach (var entry in snapshot)
        {
            await WriteLogLineAsync(http, entry, cancellationToken);
        }

        await WriteEventAsync(http, "live", null, cancellationToken);

        await foreach (var entry in broadcaster.SubscribeAsync(cancellationToken))
        {
            await WriteLogLineAsync(http, entry, cancellationToken);
        }
    }

    private static async Task WriteLogLineAsync(
        HttpContext http,
        LogEntry entry,
        CancellationToken cancellationToken)
    {
        var line = LogDisplayHelper.FormatForUi(entry);
        var payload = JsonSerializer.Serialize(new { line }, JsonOptions);
        await http.Response.WriteAsync($"event: log\ndata: {payload}\n\n", cancellationToken);
        await http.Response.Body.FlushAsync(cancellationToken);
    }

    private static async Task WriteEventAsync(
        HttpContext http,
        string eventName,
        int? count,
        CancellationToken cancellationToken)
    {
        var payload = count.HasValue
            ? JsonSerializer.Serialize(new { count = count.Value }, JsonOptions)
            : "{}";
        await http.Response.WriteAsync(
            $"event: {eventName}\ndata: {payload}\n\n",
            cancellationToken);
        await http.Response.Body.FlushAsync(cancellationToken);
    }
}
