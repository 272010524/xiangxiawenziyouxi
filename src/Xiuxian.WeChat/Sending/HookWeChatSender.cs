using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.WeChat.Inbound;

namespace Xiuxian.WeChat.Sending;

public sealed class HookWeChatSender(
    IHttpClientFactory httpClientFactory,
    IOptions<HookOptions> options,
    HookTrafficLogger trafficLogger,
    ILogger<HookWeChatSender> logger) : IWeChatSender
{
    public async Task SendAsync(OutboundMessage message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message.Text))
            return;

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
            trafficLogger.LogOutbound($"▶ POST {path} → {message.ChatId}", json);

            try
            {
                var response = await client.PostAsJsonAsync(baseUrl + path, body, cancellationToken);
                var respBody = await response.Content.ReadAsStringAsync(cancellationToken);
                trafficLogger.LogOutbound(
                    $"▶ 响应 {(int)response.StatusCode}",
                    respBody,
                    response.IsSuccessStatusCode ? "INFO" : "WARN");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "发送微信消息失败");
                trafficLogger.LogOutbound($"▶ 发送失败 {ex.Message}", ex.ToString(), "ERROR");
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
