using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Logging;

namespace Xiuxian.WeChat.Inbound;

/// <summary>
/// 记录所有到达 Kestrel 的 HTTP 请求（便于确认 Hook 是否打到错误路径）。
/// </summary>
public sealed class HookHttpRequestLoggingMiddleware(
    RequestDelegate next,
    ILogBroadcaster logBroadcaster,
    ILogger<HookHttpRequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? "/";

        if (method is "POST" or "PUT" or "PATCH")
        {
            context.Request.EnableBuffering();
            using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
            var body = await reader.ReadToEndAsync(context.RequestAborted);
            context.Request.Body.Position = 0;

            if (!string.IsNullOrWhiteSpace(body))
            {
                logger.LogDebug("HTTP {Method} {Path} {Bytes}B", method, path, body.Length);
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.System,
                    "INFO",
                    $"◆ HTTP 入站 {method} {path} | {body.Length}B",
                    null));
            }
        }

        await next(context);
    }
}
