using System.Net.Http;
using System.Text;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.Infrastructure.Hosting;

/// <summary>
/// Hook 会话就绪时触发 wechat_init 等，避免 TCP 已连但未同步好友/群列表导致无推送。
/// </summary>
public sealed class HookSessionCoordinator(
    IHttpClientFactory httpClientFactory,
    HookWechatToolsConfigSync configSync,
    HookContactDirectorySync contactSync,
    ILogBroadcaster logBroadcaster,
    ILogger<HookSessionCoordinator> logger)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTimeOffset _lastInitAt = DateTimeOffset.MinValue;
    private int _tcpSessionInitOnce;
    private bool _antiRevokeDone;
    private bool _chatRoomsSynced;

    public async Task OnTcpSessionConnectedAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.CompareExchange(ref _tcpSessionInitOnce, 1, 0) != 0)
            return;

        await configSync.TryApplyAsync(cancellationToken);
        await TryWeChatInitAsync("TCP 首次连入", cancellationToken);
    }

    /// <summary>假死急救后允许 TCP 重连再次 wechat_init / 同步群列表。</summary>
    public void ResetForStaleRecovery()
    {
        Interlocked.Exchange(ref _tcpSessionInitOnce, 0);
        _chatRoomsSynced = false;
        _lastInitAt = DateTimeOffset.MinValue;
    }

    public async Task TryWeChatInitAsync(string reason, CancellationToken cancellationToken = default, bool bypassCooldown = false)
    {
        if (!bypassCooldown && DateTimeOffset.UtcNow - _lastInitAt < TimeSpan.FromMinutes(10))
            return;

        if (!await _gate.WaitAsync(TimeSpan.FromSeconds(20), cancellationToken))
            return;

        try
        {
            var client = httpClientFactory.CreateClient("HookApi");
            using var content = new StringContent("{}", Encoding.UTF8, "application/json");
            using var response = await client.PostAsync("api/wechat_init", content, cancellationToken);
            _lastInitAt = DateTimeOffset.UtcNow;
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                response.IsSuccessStatusCode ? "INFO" : "WARN",
                $"wechat_init（{reason}）=> {(int)response.StatusCode} {Truncate(body, 120)}",
                null));
            logger.LogInformation("wechat_init {Reason} => {Status}", reason, response.StatusCode);

            if (response.IsSuccessStatusCode)
            {
                await configSync.TryApplyAsync(cancellationToken);
                await TryEnableAntiRevokeAsync(cancellationToken);
                await TrySyncChatRoomsOnceAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "wechat_init failed ({Reason})", reason);
            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.System,
                "WARN",
                $"wechat_init 失败（{reason}）：{ex.Message}",
                null));
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task TrySyncChatRoomsOnceAsync(CancellationToken cancellationToken)
    {
        if (_chatRoomsSynced) return;
        _chatRoomsSynced = true;
        await contactSync.SyncChatRoomsAsync(cancellationToken);
    }

    private async Task TryEnableAntiRevokeAsync(CancellationToken cancellationToken)
    {
        if (_antiRevokeDone) return;
        try
        {
            var client = httpClientFactory.CreateClient("HookApi");
            using var content = new StringContent("""{"swtich":"true"}""", Encoding.UTF8, "application/json");
            using var response = await client.PostAsync("api/anti_revoke", content, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                _antiRevokeDone = true;
                logger.LogDebug("anti_revoke => {Status}", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "anti_revoke failed");
        }
    }

    private static string Truncate(string? s, int max) =>
        string.IsNullOrEmpty(s) || s.Length <= max ? s ?? "" : s[..max] + "…";
}
