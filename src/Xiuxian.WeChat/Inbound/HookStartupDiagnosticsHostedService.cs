using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.WeChat.Inbound;

/// <summary>启动时探测端口并尝试读取 Hook 配置，便于排查「收不到消息」。</summary>
public sealed class HookStartupDiagnosticsHostedService(
    IHttpClientFactory httpClientFactory,
    IOptions<HookOptions> options,
    ILogBroadcaster logBroadcaster,
    ILogger<HookStartupDiagnosticsHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        var opts = options.Value;
        var httpBase = opts.CallbackListenUrl.TrimEnd('/');
        var tcpPort = opts.TcpPort;

        Publish($"诊断：收消息 HTTP={httpBase}（PUT /主动推送的群聊消息 等）| TCP={opts.TcpListenAddress}:{tcpPort} | 发消息 HookAPI={opts.HookApiBaseUrl}");

        try
        {
            using var probe = new TcpClient();
            await probe.ConnectAsync(opts.TcpListenAddress, tcpPort, stoppingToken).AsTask()
                .WaitAsync(TimeSpan.FromMilliseconds(500), stoppingToken);
            if (probe.Connected)
            {
                var hint = opts.TcpConnectWhenPortBusy
                    ? "本程序将尝试主动连接（不推荐，可能仍收不到消息）"
                    : "本程序将每 5 秒重试监听；请完全退出微信后先启动本程序再 inject";
                Publish($"诊断：TCP {tcpPort} 已被占用（多为微信 Hook）→ {hint}", "WARN");
            }
        }
        catch (TimeoutException)
        {
            Publish($"诊断：TCP {tcpPort} 暂无监听（本程序将监听，等待 inject 连入）");
        }
        catch (Exception ex)
        {
            Publish($"诊断：TCP {tcpPort} 探测 — {ex.Message}");
        }

        try
        {
            var client = httpClientFactory.CreateClient("HookProbe");
            using var resp = await client.GetAsync($"{httpBase}/api/recvMsg", stoppingToken);
            Publish($"诊断：HTTP 5000 自检 GET /api/recvMsg => {(int)resp.StatusCode}");
        }
        catch (Exception ex)
        {
            Publish($"诊断：HTTP 5000 不可达 — {ex.Message}", "WARN");
        }

        await TryReadHookConfigPathAsync(stoppingToken);
    }

    private async Task TryReadHookConfigPathAsync(CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient("HookApi");
            using var content = new StringContent("{}", Encoding.UTF8, "application/json");
            using var resp = await client.PostAsync("api/get_config_path", content, cancellationToken);
            var body = await resp.Content.ReadAsStringAsync(cancellationToken);
            if (!resp.IsSuccessStatusCode) return;

            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("configPath", out var cp))
            {
                var path = cp.GetString();
                if (!string.IsNullOrEmpty(path))
                    Publish($"诊断：Hook 配置路径 {path}");
            }
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "get_config_path failed");
        }
    }

    private void Publish(string message, string level = "INFO") =>
        logBroadcaster.Publish(new LogEntry(DateTimeOffset.UtcNow, LogCategory.System, level, message, null));
}
