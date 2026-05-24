using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Game.Abstractions.Pipeline;
using Xiuxian.Infrastructure.Hosting;
using Xiuxian.WeChat.Parsing;

namespace Xiuxian.WeChat.Endpoints;

public static class RecvMsgEndpoint
{
    public static void MapRecvMsg(this IEndpointRouteBuilder routes, string path = "/api/recvMsg")
    {
        routes.MapPost(path, HandleAsync);
        routes.MapMethods(path, ["GET", "HEAD"], () => Results.Ok(new { ok = true, service = "Xiuxian" }));
    }

    private static async Task<IResult> HandleAsync(
        HttpContext http,
        IMessagePipeline pipeline,
        ConnectionState connectionState,
        ILogBroadcaster logBroadcaster,
        ILoggerFactory loggerFactory)
    {
        using var reader = new StreamReader(http.Request.Body, Encoding.UTF8);
        var raw = await reader.ReadToEndAsync(http.RequestAborted);
        if (string.IsNullOrWhiteSpace(raw))
            return Results.Ok(new { ok = true });

        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.HookRecv,
            "DEBUG",
            "收到 Hook 回调",
            raw.Length > 4000 ? raw[..4000] + "…" : raw));

        connectionState.NotifyCallbackReceived();

        var inbound = HookMessageParser.TryParse(raw);
        if (inbound is not null)
            await pipeline.EnqueueAsync(inbound, http.RequestAborted);

        return Results.Ok(new { ok = true });
    }
}
