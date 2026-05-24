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
    ILogger<HookConnectionMonitor> logger) : BackgroundService
{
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
                state.NotifyHookProbed(response.IsSuccessStatusCode || (int)response.StatusCode < 500);
            }
            catch (Exception ex)
            {
                state.NotifyHookProbed(false, ex.Message);
                logger.LogDebug(ex, "Hook API 探测失败");
            }

            await Task.Delay(TimeSpan.FromSeconds(options.Value.HealthCheckIntervalSeconds), stoppingToken);
        }
    }
}
