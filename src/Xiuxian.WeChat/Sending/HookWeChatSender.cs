using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.WeChat.Sending;

public sealed class HookWeChatSender(
    IHttpClientFactory httpClientFactory,
    IOptions<HookOptions> options,
    ILogBroadcaster logBroadcaster,
    ILogger<HookWeChatSender> logger) : IWeChatSender
{
    public async Task SendAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        var chunks = SplitMessage(message.Text, options.Value.MaxMessageLength);
        var client = httpClientFactory.CreateClient("HookApi");
        var baseUrl = options.Value.HookApiBaseUrl.TrimEnd('/');

        foreach (var chunk in chunks)
        {
            object body;
            string path;

            if (message.AtWxIds is { Count: > 0 } && message.ChatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase))
            {
                path = "/api/send_at_text";
                body = new
                {
                    roomId = message.ChatId,
                    wxids = string.Join(",", message.AtWxIds),
                    msg = chunk
                };
            }
            else
            {
                path = "/api/send_text_msg";
                body = new { wxid = message.ChatId, msg = chunk };
            }

            var json = JsonSerializer.Serialize(body);
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.HookSend,
                "INFO",
                $"POST {path}",
                json));

            try
            {
                var response = await client.PostAsJsonAsync(baseUrl + path, body, cancellationToken);
                var respBody = await response.Content.ReadAsStringAsync(cancellationToken);
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.HookSend,
                    response.IsSuccessStatusCode ? "INFO" : "WARN",
                    $"响应 {(int)response.StatusCode}",
                    respBody));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "发送微信消息失败");
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.HookSend,
                    "ERROR",
                    ex.Message,
                    ex.ToString()));
                throw;
            }

            if (options.Value.SendDelayMs > 0)
                await Task.Delay(options.Value.SendDelayMs, cancellationToken);
        }
    }

    private static IEnumerable<string> SplitMessage(string text, int maxLen)
    {
        if (string.IsNullOrEmpty(text)) yield break;
        if (text.Length <= maxLen)
        {
            yield return text;
            yield break;
        }

        for (var i = 0; i < text.Length; i += maxLen)
        {
            var len = Math.Min(maxLen, text.Length - i);
            yield return text.Substring(i, len);
        }
    }
}
