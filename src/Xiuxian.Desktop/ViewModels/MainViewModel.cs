using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using System.Windows.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Desktop.Hosting;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Bot;
using Xiuxian.Desktop.Logging;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Hosting;
using Xiuxian.Infrastructure.Logging;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Paths;
using Microsoft.Extensions.Configuration;
using Xiuxian.Game.Abstractions.Pipeline;

namespace Xiuxian.Desktop.ViewModels;

public enum DashboardPage
{
    Home,
    Members,
    Config,
    Logs
}

public sealed partial class MainViewModel : IDisposable
{
    private readonly ApplicationHost _host;
    private readonly Dispatcher _dispatcher;
    private CancellationTokenSource? _logCts;
    private CancellationTokenSource? _statsCts;
    private readonly int _uiMaxLogEntries;
    private readonly LogUiBuffer _logUiBuffer;
    private volatile bool _captureUiLogs;
    private DispatcherTimer? _logFlushTimer;
    private DispatcherTimer? _connectionUiDebounceTimer;
    private DispatcherTimer? _botSettingsUiDebounceTimer;
    private HookConnectionStatus _lastUiConnectionStatus = HookConnectionStatus.Unknown;
    private long _lastUiTotalCallbacks = -1;
    private string? _lastUiLastCallbackText;
    private string _lastInjectCommandText = "";

    public DashboardPage CurrentPage { get; private set; } = DashboardPage.Home;

    public string ConnectionStatusText { get; private set; } = "启动中…";
    public string CallbackUrl { get; private set; } = "";
    public string TcpInboundUrl { get; private set; } = "";
    public string HookApiUrl { get; private set; } = "";
    public string LastCallbackText { get; private set; } = "-";
    public string TotalCallbacksText { get; private set; } = "0";
    public string InjectCommandText { get; private set; } = "";
    public int RegisteredPlayerCount { get; private set; }
    public int BoundGroupCount { get; private set; }
    public string DataPathsHintText { get; private set; } = "";
    public string CallbackHintText { get; private set; } = "";
    public string BoundGroupText { get; private set; } = "未绑定（绑定前仅记录日志，不响应游戏指令）";
    public string BotSettingsPathText { get; private set; } = "";
    public string BindGroupInput { get; set; } = "";
    public string SwitchOldGroupInput { get; set; } = "";
    public string SwitchNewGroupInput { get; set; } = "";
    public string LogDirectoryText { get; private set; } = "";
    public string LogFileHintText { get; private set; } = "";
    public string HookDiagnosticsText { get; private set; } = "诊断初始化中…";

    public ObservableCollection<string> RecentGroupOptions { get; } = new();
    public ObservableCollection<string> BoundGroupOptions { get; } = new();

    public event Action? StateChanged;
    /// <summary>成员页局部刷新（避免每条 Hook 消息重建整窗）。</summary>
    public event Action? MembersUiChanged;
    public event Action? ConfigStateChanged;
    public event Action<string>? LogTextUpdated;
    public event Action<IReadOnlyList<string>>? LogLinesPrepended;
    public event Action? LogsCleared;

    public MainViewModel(ApplicationHost host, Dispatcher dispatcher)
    {
        _host = host;
        _dispatcher = dispatcher;
        _uiMaxLogEntries = ReadUiMaxLogEntries(host.Configuration);
        _logUiBuffer = new LogUiBuffer(_uiMaxLogEntries);
        var httpBase = _host.Configuration["Hook:CallbackListenUrl"] ?? "http://127.0.0.1:5000";
        var recvPath = _host.Configuration["Hook:RecvMsgPath"] ?? "/api/recvMsg";
        var tcpPort = _host.Configuration["Hook:TcpPort"] ?? "61108";
        var tcpAddr = _host.Configuration["Hook:TcpListenAddress"] ?? "127.0.0.1";
        CallbackUrl = $"{httpBase.TrimEnd('/')}{recvPath}（健康检查）| Hook推送→{httpBase.TrimEnd('/')}/主动推送…";
        TcpInboundUrl = $"{tcpAddr}:{tcpPort}（TCP 兜底接收，HTTP 同时可用）";
        HookApiUrl = _host.Configuration["Hook:HookApiBaseUrl"] ?? "";
        InjectCommandText = BuildInjectCommand();
        _lastInjectCommandText = InjectCommandText;
        _host.ConnectionState.Changed += OnConnectionChanged;
        _host.BotSettings.Changed += OnBotSettingsChanged;
        LogDirectoryText = _host.DataPaths.LogsDir;
        LogFileHintText = $"今日主日志：{_host.DataPaths.GetTodayAppLogPath()}";
        BotSettingsPathText = $"绑定配置：{_host.BotSettings.SettingsFilePath}（更新程序不覆盖）";
        DataPathsHintText =
            $"数据库：{_host.DataPaths.DatabaseFile} · 群配置见 bot_settings.json";
        OnConnectionChanged();
        RefreshBotSettings();
    }

    public async Task SyncChatRoomsFromWeChatAsync()
    {
        var sync = _host.Services?.GetService<HookContactDirectorySync>();
        if (sync is null)
            throw new InvalidOperationException("服务未就绪，请稍候再试");
        var count = await sync.SyncChatRoomsAsync();
        RefreshBotSettings();
        StateChanged?.Invoke();
        if (count == 0)
            throw new InvalidOperationException("未同步到群，请确认 Hook 在线且已登录微信");
    }

    public void BindGroupFromUi()
    {
        if (string.IsNullOrWhiteSpace(BindGroupInput))
            return;
        _host.BotSettings.BindGroup(BindGroupInput.Trim());
        RefreshBotSettings();
    }

    public void UnbindGroupFromUi()
    {
        if (string.IsNullOrWhiteSpace(BindGroupInput))
            return;
        _host.BotSettings.UnbindGroup(BindGroupInput.Trim());
        RefreshBotSettings();
    }

    public void UnbindAllFromUi()
    {
        _host.BotSettings.UnbindAll();
        RefreshBotSettings();
    }

    public void SwitchBoundGroupFromUi()
    {
        if (string.IsNullOrWhiteSpace(SwitchOldGroupInput) || string.IsNullOrWhiteSpace(SwitchNewGroupInput))
            return;
        _host.BotSettings.ReplaceBoundGroup(SwitchOldGroupInput.Trim(), SwitchNewGroupInput.Trim());
        RefreshBotSettings();
    }

    private void OnBotSettingsChanged() => ScheduleBotSettingsUiRefresh();

    private void ScheduleBotSettingsUiRefresh()
    {
        void Arm()
        {
            _botSettingsUiDebounceTimer ??= new DispatcherTimer(DispatcherPriority.Background, _dispatcher);
            _botSettingsUiDebounceTimer.Stop();
            _botSettingsUiDebounceTimer.Interval = TimeSpan.FromSeconds(2);
            _botSettingsUiDebounceTimer.Tick -= OnBotSettingsUiDebounceTick;
            _botSettingsUiDebounceTimer.Tick += OnBotSettingsUiDebounceTick;
            _botSettingsUiDebounceTimer.Start();
        }

        if (_dispatcher.CheckAccess())
            Arm();
        else
            _dispatcher.BeginInvoke(Arm);
    }

    private void OnBotSettingsUiDebounceTick(object? sender, EventArgs e)
    {
        _botSettingsUiDebounceTimer?.Stop();
        RefreshBotSettings();
    }

    private void RefreshBotSettings()
    {
        var bound = _host.BotSettings.GetBoundChatRooms();
        BoundGroupCount = bound.Count;
        if (bound.Count == 0)
        {
            BoundGroupText = "未绑定（绑定前仅记录日志，不响应游戏指令）";
        }
        else
        {
            var sb = new StringBuilder();
            sb.AppendLine($"已绑定 {bound.Count} 个群（多群互通、数据共享）：");
            foreach (var g in bound)
                sb.AppendLine($"  • {g.Name}\n    {g.Id}");
            BoundGroupText = sb.ToString().TrimEnd();
        }

        RecentGroupOptions.Clear();
        foreach (var r in _host.BotSettings.GetRecentChatRooms())
            RecentGroupOptions.Add($"{r.Name} | {r.Id}");

        BoundGroupOptions.Clear();
        foreach (var g in bound)
            BoundGroupOptions.Add($"{g.Name} | {g.Id}");

        StateChanged?.Invoke();
    }

    public async Task InitializeAsync()
    {
        _logCts = new CancellationTokenSource();
        _statsCts = new CancellationTokenSource();
        _logFlushTimer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(180)
        };
        _logFlushTimer.Tick += (_, _) => FlushLogBufferToUi();
        _logFlushTimer.Start();
        _ = Task.Run(() => PumpLogsAsync(_logCts.Token));
        _ = Task.Run(() => RefreshStatsLoopAsync(_statsCts.Token));
        LoadItemOptions();
        await Task.CompletedTask;
    }

    public void NavigateTo(DashboardPage page)
    {
        var wasLogs = CurrentPage == DashboardPage.Logs;
        CurrentPage = page;
        SetUiLogCapture(page == DashboardPage.Logs);
        if (!wasLogs && page == DashboardPage.Logs)
            LoadRecentLogsForUi();
        else if (wasLogs && page != DashboardPage.Logs)
            _logUiBuffer.DiscardPending();

        StateChanged?.Invoke();
        if (page == DashboardPage.Members)
            _ = RefreshMembersAsync();
    }

    public void ClearLogs()
    {
        _dispatcher.Invoke(() =>
        {
            _logUiBuffer.Clear();
            LogsCleared?.Invoke();
        });
    }

    private void FlushLogBufferToUi()
    {
        if (!_captureUiLogs)
            return;

        var lines = _logUiBuffer.FlushBatchIncremental();
        if (lines is { Count: > 0 })
            LogLinesPrepended?.Invoke(lines);
    }

    private void LoadRecentLogsForUi()
    {
        _dispatcher.Invoke(() =>
        {
            _logUiBuffer.Clear();
            var snapshot = _host.LogBroadcaster.GetRecentSnapshot(_uiMaxLogEntries);
            foreach (var entry in snapshot)
                _logUiBuffer.Enqueue(LogDisplayHelper.FormatForUi(entry));

            _logUiBuffer.FlushBatchIncremental(maxBatch: _uiMaxLogEntries);
            LogTextUpdated?.Invoke(_logUiBuffer.Snapshot());
        });
    }

    private void SetUiLogCapture(bool capture)
    {
        _captureUiLogs = capture;
        if (!capture)
            _logUiBuffer.DiscardPending();
    }

    private static int ReadUiMaxLogEntries(IConfiguration configuration)
    {
        if (int.TryParse(configuration["Logging:UiMaxEntries"], out var n) && n > 0)
            return Math.Clamp(n, 100, 2000);
        return 500;
    }

    public string RefreshInjectCommandText()
    {
        InjectCommandText = BuildInjectCommand();
        StateChanged?.Invoke();
        return InjectCommandText;
    }

    public bool TryCopyInjectToClipboard() => ClipboardHelper.TrySetText(InjectCommandText);

    public async Task<(bool Ok, string Message)> ClearAllGameDataAsync(CancellationToken cancellationToken = default)
    {
        var sp = _host.Services;
        if (sp is null) return (false, "服务未就绪");

        await using var scope = sp.CreateAsyncScope();
        var admin = scope.ServiceProvider.GetRequiredService<IPlayerAdminService>();
        var result = await admin.ClearAllGameDataAsync(cancellationToken);
        if (!result.Ok) return result;

        _dispatcher.Invoke(() =>
        {
            RegisteredPlayerCount = 0;
            StateChanged?.Invoke();
        });

        if (CurrentPage == DashboardPage.Members)
            await RefreshMembersAsync(cancellationToken);

        return result;
    }

    private void OnConnectionChanged()
    {
        var s = _host.ConnectionState;
        ConnectionStatusText = s.Status switch
        {
            HookConnectionStatus.FullyConnected => "● 已连接（回调 + Hook API）",
            HookConnectionStatus.HookApiOnline => "● Hook API 在线（等待消息回调）",
            HookConnectionStatus.CallbackReady => "● 本机回调服务就绪",
            HookConnectionStatus.Disconnected => "○ Hook API 离线",
            _ => "… 检测中"
        };

        LastCallbackText = s.LastCallbackAt?.ToLocalTime().ToString("HH:mm:ss") ?? "-";
        TotalCallbacksText = s.TotalCallbacks.ToString();

        var tcpPort = _host.Configuration["Hook:TcpPort"] ?? "61108";
        var activePort = _host.Services?.GetService<HookTcpListenState>()?.ActivePort;
        var effectivePort = activePort is > 0 ? activePort.Value.ToString() : tcpPort;
        var hookOpts = new Infrastructure.Configuration.HookOptions
        {
            AutoStartInject = string.Equals(_host.Configuration["Hook:AutoStartInject"], "true", StringComparison.OrdinalIgnoreCase),
            AutoRefreshInject = !string.Equals(_host.Configuration["Hook:AutoRefreshInject"], "false", StringComparison.OrdinalIgnoreCase)
        };
        var autoReconnect = HookInjectRefreshPolicy.ShouldReconnectSession(hookOpts);
        CallbackHintText = s.TotalCallbacks == 0 && s.Status != HookConnectionStatus.Disconnected
            ? autoReconnect
                ? $"尚未收到消息。请确认微信已 inject 并登录（TCP {effectivePort}）；程序将自动重连 TCP，不会弹出微信登录。"
                : $"尚未收到消息。请先手动 inject 并登录微信，再启动本程序（TCP {effectivePort}）。"
            : s.Status == HookConnectionStatus.FullyConnected
                ? "消息入站正常。玩家发【菜单】或任意指令后，请在「日志」页查看。"
                : s.TcpListening
                    ? $"TCP 通道就绪 ({s.TcpEndpoint ?? "—"})。"
                    : "";

        InjectCommandText = BuildInjectCommand();
        var injectChanged = !string.Equals(InjectCommandText, _lastInjectCommandText, StringComparison.Ordinal);
        _lastInjectCommandText = InjectCommandText;

        var statusChanged = s.Status != _lastUiConnectionStatus;
        var callbacksChanged = s.TotalCallbacks != _lastUiTotalCallbacks;
        var lastCbChanged = LastCallbackText != _lastUiLastCallbackText;
        if (!statusChanged && !callbacksChanged && !lastCbChanged && !injectChanged)
            return;

        _lastUiConnectionStatus = s.Status;
        _lastUiTotalCallbacks = s.TotalCallbacks;
        _lastUiLastCallbackText = LastCallbackText;
        RefreshHookDiagnostics();

        ScheduleConnectionUiRefresh(statusChanged ? TimeSpan.FromMilliseconds(0) : TimeSpan.FromMilliseconds(500));
    }

    private void ScheduleConnectionUiRefresh(TimeSpan delay)
    {
        void Arm()
        {
            _connectionUiDebounceTimer ??= new DispatcherTimer(DispatcherPriority.Background, _dispatcher);
            _connectionUiDebounceTimer.Stop();
            _connectionUiDebounceTimer.Interval = delay;
            _connectionUiDebounceTimer.Tick -= OnConnectionUiDebounceTick;
            _connectionUiDebounceTimer.Tick += OnConnectionUiDebounceTick;
            _connectionUiDebounceTimer.Start();
        }

        if (_dispatcher.CheckAccess())
            Arm();
        else
            _dispatcher.BeginInvoke(Arm);
    }

    private void OnConnectionUiDebounceTick(object? sender, EventArgs e)
    {
        _connectionUiDebounceTimer?.Stop();
        StateChanged?.Invoke();
    }

    private async Task PumpLogsAsync(CancellationToken cancellationToken)
    {
        await foreach (var entry in _host.LogBroadcaster.SubscribeAsync(cancellationToken))
        {
            if (!_captureUiLogs)
                continue;

            _logUiBuffer.Enqueue(LogDisplayHelper.FormatForUi(entry));
        }
    }

    private async Task RefreshStatsLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var count = await QueryPlayerCountAsync(cancellationToken);
                _dispatcher.Invoke(() =>
                {
                    if (RegisteredPlayerCount == count)
                    {
                        RefreshHookDiagnostics();
                        return;
                    }
                    RegisteredPlayerCount = count;
                    RefreshHookDiagnostics();
                    StateChanged?.Invoke();
                });
            }
            catch
            {
                // DB may not be ready on first tick
            }

            await Task.Delay(TimeSpan.FromSeconds(15), cancellationToken);
        }
    }

    private void RefreshHookDiagnostics()
    {
        var diagnostics = _host.Services?.GetService<IHookPipelineDiagnostics>();
        if (diagnostics is null)
        {
            HookDiagnosticsText = "诊断服务未注册";
            return;
        }

        var snapshot = diagnostics.Snapshot();
        HookDiagnosticsText =
            $"接收:{snapshot.TotalReceived} 解析失败:{snapshot.TotalParseFailed} 过滤:{snapshot.TotalFiltered} 路由/派发:{snapshot.TotalDispatched} 失败:{snapshot.TotalFailed}\n" +
            $"最近成功:{snapshot.LastSuccessAt?.ToLocalTime().ToString("HH:mm:ss") ?? "-"} 最近失败:{snapshot.LastFailureAt?.ToLocalTime().ToString("HH:mm:ss") ?? "-"} 连续失败:{snapshot.ConsecutiveFailures} 失败阶段:{snapshot.LastFailureStage ?? "-"}";
    }

    private async Task<int> QueryPlayerCountAsync(CancellationToken cancellationToken)
    {
        var sp = _host.Services;
        if (sp is null) return 0;
        await using var scope = sp.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<XiuxianDbContext>();
        return await db.Players.CountAsync(cancellationToken);
    }

    private string BuildInjectCommand()
    {
        var inject = _host.Configuration["Hook:InjectExePath"] ?? "x64 inject.exe";
        var weixin = _host.Configuration["Hook:WeixinExePath"] ?? "";
        var dll = _host.Configuration["Hook:InjectDllPath"] ?? "";
        var defaultTcp = int.TryParse(_host.Configuration["Hook:TcpPort"], out var p) ? p : 61108;
        var activeTcp = _host.Services?.GetService<HookTcpListenState>()?.ActivePort ?? 0;
        var opts = new Infrastructure.Configuration.HookOptions
        {
            CallbackListenUrl = _host.Configuration["Hook:CallbackListenUrl"] ?? "http://127.0.0.1:5000",
            RecvMsgPath = _host.Configuration["Hook:RecvMsgPath"] ?? "/api/recvMsg",
            ReceiveMode = _host.Configuration["Hook:ReceiveMode"] ?? Infrastructure.Configuration.HookReceiveModes.Tcp,
            HookApiBaseUrl = _host.Configuration["Hook:HookApiBaseUrl"] ?? "http://127.0.0.1:19088",
            TcpPort = activeTcp > 0 ? activeTcp : defaultTcp,
            TcpListenAddress = _host.Configuration["Hook:TcpListenAddress"] ?? "127.0.0.1"
        };
        var json = Infrastructure.Configuration.HookInjectArgsBuilder.Build(opts, opts.TcpPort);

        return $"\"{inject}\" \"{weixin}\" \"{dll}\" \"{json}\"";
    }

    public void Dispose()
    {
        _host.ConnectionState.Changed -= OnConnectionChanged;
        _host.BotSettings.Changed -= OnBotSettingsChanged;
        _logFlushTimer?.Stop();
        _connectionUiDebounceTimer?.Stop();
        _botSettingsUiDebounceTimer?.Stop();
        _logCts?.Cancel();
        _statsCts?.Cancel();
    }
}
