using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// exe 运行期间持续尝试恢复 TCP 入站（config 脉冲 + wechat_init）。
/// 不启动 inject.exe，不操作微信登录；用户自行 inject 后本程序只收发消息。
/// </summary>
public sealed class HookTcpSessionRecoveryHostedService(
    IOptions<HookOptions> options,
    HookTcpListenState tcpListenState,
    ConnectionState connectionState,
    IHttpClientFactory httpClientFactory,
    HookWechatToolsConfigSync configSync,
    HookSessionCoordinator sessionCoordinator,
    ILogBroadcaster logBroadcaster,
    ILogger<HookTcpSessionRecoveryHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.EnableTcpSessionRecovery)
        {
            Publish("TCP 会话自动恢复已关闭（EnableTcpSessionRecovery=false）。");
            return;
        }

        Publish($"Hook 入站：TCP 优先（{options.Value.ReceiveMode}）。本程序不 inject/不登录微信，仅接收并回复。");

        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        await WaitForTcpListenerAsync(stoppingToken);
        await configSync.TryApplyAsync(stoppingToken);

        var interval = TimeSpan.FromSeconds(Math.Max(5, options.Value.TcpRecoveryIntervalSeconds));
        var startupAttempts = Math.Max(1, options.Value.TcpRecoveryMaxAttempts);

        for (var i = 0; i < startupAttempts && !stoppingToken.IsCancellationRequested; i++)
        {
            if (await TryRecoverOnceAsync($"启动恢复 {i + 1}/{startupAttempts}", stoppingToken))
                return;
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (NeedsRecovery())
                    await TryRecoverOnceAsync("周期 TCP 恢复", stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "TCP session recovery tick failed");
            }

            await Task.Delay(interval, stoppingToken);
        }
    }

    private bool NeedsRecovery() =>
        options.Value.EnableTcpListener &&
        connectionState.TcpListening &&
        string.IsNullOrEmpty(connectionState.LastTcpClient);

    private async Task<bool> TryRecoverOnceAsync(string reason, CancellationToken cancellationToken)
    {
        await configSync.TryApplyAsync(cancellationToken);
        await configSync.TryForceTcpReconnectAsync(cancellationToken);

        if (await IsHookApiOnlineAsync(cancellationToken))
            await sessionCoordinator.TryWeChatInitAsync(reason, cancellationToken, bypassCooldown: true);

        if (!string.IsNullOrEmpty(connectionState.LastTcpClient) || connectionState.TotalCallbacks > 0)
        {
            Publish("TCP 入站已就绪，可接收消息回调。");
            return true;
        }

        return false;
    }

    private async Task WaitForTcpListenerAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.EnableTcpListener)
            return;

        for (var i = 0; i < 60 && !stoppingToken.IsCancellationRequested; i++)
        {
            if (tcpListenState.ActivePort > 0)
            {
                Publish($"TCP 监听 {options.Value.TcpListenAddress}:{tcpListenState.ActivePort}");
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
        }
    }

    private async Task<bool> IsHookApiOnlineAsync(CancellationToken cancellationToken)
    {
        try
        {
            var client = httpClientFactory.CreateClient("HookProbe");
            var baseUrl = options.Value.HookApiBaseUrl.TrimEnd('/');
            using var response = await client.GetAsync(baseUrl, cancellationToken);
            return response.IsSuccessStatusCode || (int)response.StatusCode < 500;
        }
        catch
        {
            return false;
        }
    }

    private void Publish(string message, string level = "INFO") =>
        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.System,
            level,
            message,
            null));
}
