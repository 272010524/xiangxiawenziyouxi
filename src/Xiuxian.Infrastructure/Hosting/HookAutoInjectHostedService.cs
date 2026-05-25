using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 仅在进程启动时尝试自动 inject（有限次数），不轮询检测，避免反复探测微信/Hook。
/// </summary>
public sealed class HookAutoInjectHostedService(
    IOptions<HookOptions> options,
    HookInjectLauncher launcher,
    IHttpClientFactory httpClientFactory,
    ILogBroadcaster logBroadcaster,
    ILogger<HookAutoInjectHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.AutoStartInject)
            return;

        var maxAttempts = Math.Max(1, options.Value.AutoInjectMaxAttempts);
        Publish($"自动 inject：启动时最多尝试 {maxAttempts} 次（不持续轮询）");
        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);

        for (var attempt = 1; attempt <= maxAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                var opts = options.Value;
                if (!HookInjectLauncher.IsWeChatRunning(opts.WeixinExePath))
                {
                    Publish($"自动 inject 跳过（{attempt}/{maxAttempts}）：微信未运行");
                    break;
                }

                if (await IsHookApiOnlineAsync(stoppingToken))
                {
                    Publish($"自动 inject 跳过（{attempt}/{maxAttempts}）：Hook 已在线");
                    break;
                }

                var port = launcher.ResolveActiveTcpPort();
                if (launcher.TryLaunch(out var error))
                    Publish($"已自动启动 inject（{attempt}/{maxAttempts}，tcp_port={port}）");
                else
                    Publish($"自动 inject 失败（{attempt}/{maxAttempts}）：{error}", "WARN");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Auto inject attempt failed");
            }

            if (attempt < maxAttempts)
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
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
