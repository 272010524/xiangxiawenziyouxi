namespace Xiuxian.Infrastructure.Configuration;

public sealed class HookOptions
{
    public const string SectionName = "Hook";

    public string CallbackListenUrl { get; set; } = "http://127.0.0.1:5000";
    public string RecvMsgPath { get; set; } = "/api/recvMsg";
    public string WebSocketPath { get; set; } = "/ws";
    /// <summary>消息入站：both=61108+5000；tcp=仅61108；http=仅5000。</summary>
    public string ReceiveMode { get; set; } = HookReceiveModes.Tcp;
    public string HookApiBaseUrl { get; set; } = "http://127.0.0.1:19088";
    public int TcpPort { get; set; } = 61108;
    /// <summary>61108 被微信占用时改听此端口，并提示用新 tcp_port 重新 inject。</summary>
    public int TcpFallbackPort { get; set; } = 61109;
    public string TcpListenAddress { get; set; } = "127.0.0.1";
    public bool EnableTcpListener { get; set; } = true;
    /// <summary>61108 被占用时改连 Hook（inject 标准模式应为本程序监听，默认 false）。</summary>
    public bool TcpConnectWhenPortBusy { get; set; }
    /// <summary>已废弃：双连接触发自环，请保持 false。</summary>
    public bool TcpDualConnect { get; set; }
    /// <summary>http_callback_url 是否附带 RecvMsgPath（如 /api/recvMsg）。</summary>
    /// <summary>false=Hook PUT 到 http://host:5000/主动推送…（官方文档）；true=含 /api/recvMsg。</summary>
    public bool HttpCallbackIncludeRecvPath { get; set; }
    /// <summary>周期性 GET Hook API（19088）探测；默认关闭，避免频繁访问触发微信风控。</summary>
    public bool EnableHookApiProbe { get; set; }
    /// <summary>API 在线但长期无回调时强制 re-inject；默认关闭。</summary>
    public bool EnableStaleRecovery { get; set; }
    /// <summary>被动状态刷新间隔（秒），仅在未开启 API 探测时使用。</summary>
    public int PassiveStatusIntervalSeconds { get; set; } = 30;
    /// <summary>开启 API 探测时的间隔（秒）；建议 ≥60。</summary>
    public int HealthCheckIntervalSeconds { get; set; } = 60;
    public int SendDelayMs { get; set; } = 50;
    public int MaxMessageLength { get; set; } = 4000;
    public bool FilterSelfMessages { get; set; } = true;
    public string? SelfWxId { get; set; }
    /// <summary>群聊 @ 机器人时的关键词（可选），用于识别即时战斗输入。</summary>
    public string? BotAtKeyword { get; set; }
    /// <summary>exe 运行期间自动同步 config.ini 并脉冲重连 TCP（不启动 inject）。</summary>
    public bool EnableTcpSessionRecovery { get; set; } = true;
    /// <summary>周期 TCP 恢复间隔（秒）。</summary>
    public int TcpRecoveryIntervalSeconds { get; set; } = 12;
    /// <summary>启动后快速恢复尝试次数。</summary>
    public int TcpRecoveryMaxAttempts { get; set; } = 8;
    /// <summary>已废弃：本程序不再启动 inject.exe。</summary>
    [Obsolete("Inject is manual only; not used by the host.")]
    public bool AutoStartInject { get; set; }
    [Obsolete("Use EnableTcpSessionRecovery")]
    public bool AutoRefreshInject { get; set; }
    [Obsolete("Use TcpRecoveryMaxAttempts")]
    public int AutoInjectMaxAttempts { get; set; }
    public string? InjectJsonArgs { get; set; }
    /// <summary>为 true 时 Hook 文件日志写入完整 raw payload；默认仅摘要（排查时可手动开启）。</summary>
    public bool LogRawPayload { get; set; }
}
