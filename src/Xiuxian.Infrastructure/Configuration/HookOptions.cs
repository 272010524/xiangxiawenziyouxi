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
    public int HealthCheckIntervalSeconds { get; set; } = 2;
    public int SendDelayMs { get; set; } = 50;
    public int MaxMessageLength { get; set; } = 4000;
    public bool FilterSelfMessages { get; set; } = true;
    public string? SelfWxId { get; set; }
    /// <summary>群聊 @ 机器人时的关键词（可选），用于识别即时战斗输入。</summary>
    public string? BotAtKeyword { get; set; }
    public bool AutoStartInject { get; set; }
    public string? InjectExePath { get; set; }
    public string? WeixinExePath { get; set; }
    public string? InjectDllPath { get; set; }
    public string? InjectJsonArgs { get; set; }
}
