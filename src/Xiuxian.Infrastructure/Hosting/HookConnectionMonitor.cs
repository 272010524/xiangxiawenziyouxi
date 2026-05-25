using System.Net.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

public sealed class HookConnectionMonitor(
    IHttpClientFactory httpClientFactory,
    IOptions<HookOptions> options,
    ConnectionState state,
    HookSessionCoordinator sessionCoordinator,
    ILogger<HookConnectionMonitor> logger) : BackgroundService
{
    private bool _hookWasOnline;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        state.SetStatus(HookConnectionStatus.CallbackReady);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var client = httpClientFactory.CreateClient("HookProbe");
                var baseUrl = options.Value.HookApiBaseUrl.TrimEnd('/');
                using var response = await client.GetAsync(baseUrl, stoppingToken);
                var online = response.IsSuccessStatusCode || (int)response.StatusCode < 500;

                if (online && !_hookWasOnline)
                    await sessionCoordinator.TryWeChatInitAsync("Hook 刚上线", stoppingToken);

                _hookWasOnline = online;
                state.NotifyHookProbed(online);
            }
            catch (Exception ex)
            {
                _hookWasOnline = false;
                state.NotifyHookProbed(false, ex.Message);
                logger.LogDebug(ex, "Hook API 探测失败");
            }

            await Task.Delay(TimeSpan.FromSeconds(options.Value.HealthCheckIntervalSeconds), stoppingToken);
        }
    }
}
