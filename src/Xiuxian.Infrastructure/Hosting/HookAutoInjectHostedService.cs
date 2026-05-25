using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// 微信已运行但 Hook 未就绪时自动执行 inject，便于本程序或微信重启后免手动登录。
/// </summary>
public sealed class HookAutoInjectHostedService(
    IOptions<HookOptions> options,
    HookInjectLauncher launcher,
    IHttpClientFactory httpClientFactory,
    ILogBroadcaster logBroadcaster,
    ILogger<HookAutoInjectHostedService> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(8);
    private static readonly TimeSpan LaunchCooldown = TimeSpan.FromSeconds(45);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.AutoStartInject)
            return;

        Publish("自动 inject 已启用：检测到微信在运行且 Hook 离线时将尝试注入");
        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var opts = options.Value;
                if (!HookInjectLauncher.IsWeChatRunning(opts.WeixinExePath))
                {
                    await Task.Delay(PollInterval, stoppingToken);
                    continue;
                }

                if (await IsHookApiOnlineAsync(stoppingToken))
                {
                    await Task.Delay(PollInterval, stoppingToken);
                    continue;
                }

                if (!launcher.CanLaunchAgain(LaunchCooldown))
                {
                    await Task.Delay(PollInterval, stoppingToken);
                    continue;
                }

                var port = launcher.ResolveActiveTcpPort();
                if (launcher.TryLaunch(out var error))
                    Publish($"已自动启动 inject（微信在运行、Hook API 未响应，tcp_port={port}）");
                else
                    Publish($"自动 inject 失败：{error}", "WARN");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Auto inject poll failed");
            }

            await Task.Delay(PollInterval, stoppingToken);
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
