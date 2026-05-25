using System.Net.WebSockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xiuxian.WeChat.Inbound;

namespace Xiuxian.WeChat.Endpoints;

/// <summary>
/// Hook config.ini 中 RecvWSUrl（如 ws://127.0.0.1:5000/ws）由本机托管，微信 Hook 连入推送消息。
/// </summary>
public static class HookWebSocketEndpoint
{
    public static void MapHookWebSocket(this WebApplication app, string path = "/ws")
    {
        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(30) });

        app.Map(path, async (HttpContext http) =>
        {
            if (!http.WebSockets.IsWebSocketRequest)
            {
                http.Response.StatusCode = StatusCodes.Status400BadRequest;
                await http.Response.WriteAsync("WebSocket required", http.RequestAborted);
                return;
            }

            using var socket = await http.WebSockets.AcceptWebSocketAsync();
            var processor = http.RequestServices.GetRequiredService<HookInboundProcessor>();
            var remote = http.Connection.RemoteIpAddress?.ToString() ?? "?";
            await ReceiveLoopAsync(socket, processor, remote, path, http.RequestAborted);
        });
    }

    private static async Task ReceiveLoopAsync(
        WebSocket socket,
        HookInboundProcessor processor,
        string remote,
        string path,
        CancellationToken cancellationToken)
    {
        var chunk = new byte[64 * 1024];
        var pending = new StringBuilder();

        try
        {
            while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var result = await socket.ReceiveAsync(chunk, cancellationToken);
                if (result.MessageType == WebSocketMessageType.Close)
                    break;

                if (result.Count > 0 && result.MessageType == WebSocketMessageType.Text)
                    pending.Append(Encoding.UTF8.GetString(chunk, 0, result.Count));

                if (!result.EndOfMessage)
                    continue;

                var text = pending.ToString().Trim();
                pending.Clear();
                if (text.Length > 0)
                    await processor.ProcessAsync(text, "WS", $"{remote}{path}", cancellationToken);
            }

            if (pending.Length > 0)
            {
                var tail = pending.ToString().Trim();
                if (tail.Length > 0)
                    await processor.ProcessAsync(tail, "WS", $"{remote}{path} (tail)", cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // shutdown
        }
        catch (WebSocketException)
        {
            // client gone
        }
    }
}
