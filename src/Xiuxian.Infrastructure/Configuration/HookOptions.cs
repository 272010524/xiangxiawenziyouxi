namespace Xiuxian.Infrastructure.Configuration;

public sealed class HookOptions
{
    public const string SectionName = "Hook";

    public string CallbackListenUrl { get; set; } = "http://127.0.0.1:5000";
    public string RecvMsgPath { get; set; } = "/api/recvMsg";
    public string WebSocketPath { get; set; } = "/ws";
    /// <summary>消息入站：both=61108+5000；tcp=仅61108；http=仅5000。</summary>
    public string ReceiveMode { get; set; } = HookReceiveModes.Both;
    public string HookApiBaseUrl { get; set; } = "http://127.0.0.1:19088";
    public int TcpPort { get; set; } = 61108;
    /// <summary>61108 被占用时改听此端口；须在外部 Hook 中改用对应 tcp_port 后重新连入。</summary>
    public int TcpFallbackPort { get; set; } = 61109;
    public string TcpListenAddress { get; set; } = "127.0.0.1";
    public bool EnableTcpListener { get; set; } = true;
    /// <summary>61108 被占用时改连 Hook（标准模式应为本程序监听，默认 false）。</summary>
    public bool TcpConnectWhenPortBusy { get; set; }
    /// <summary>已废弃：双连接触发自环，请保持 false。</summary>
    public bool TcpDualConnect { get; set; }
    /// <summary>false=Hook PUT 到 http://host:5000/；true=含 RecvMsgPath。</summary>
    public bool HttpCallbackIncludeRecvPath { get; set; }
    /// <summary>exe 启动后自动同步 config、TCP 脉冲、wechat_init（不启动 inject）。</summary>
    public bool EnableSessionRecovery { get; set; } = true;
    /// <summary>启动恢复最大尝试次数。</summary>
    public int SessionRecoveryMaxAttempts { get; set; } = 5;
    /// <summary>Hook API 在线但无 TCP/回调持续该秒数后触发孤儿恢复。</summary>
    public int OrphanTcpRecoverySeconds { get; set; } = 15;
    /// <summary>周期性 GET Hook API（19088）探测在线状态；默认关闭。</summary>
    public bool EnableHookApiProbe { get; set; }
    /// <summary>被动状态刷新间隔（秒），未开启 API 探测时使用。</summary>
    public int PassiveStatusIntervalSeconds { get; set; } = 30;
    /// <summary>开启 API 探测时的间隔（秒）；建议 ≥60。</summary>
    public int HealthCheckIntervalSeconds { get; set; } = 60;
    public int SendDelayMs { get; set; } = 50;
    public int MaxMessageLength { get; set; } = 4000;
    public bool FilterSelfMessages { get; set; } = true;
    public string? SelfWxId { get; set; }
    public string? BotAtKeyword { get; set; }
    /// <summary>为 true 时 Hook 文件日志写入完整 raw payload。</summary>
    public bool LogRawPayload { get; set; }
}
