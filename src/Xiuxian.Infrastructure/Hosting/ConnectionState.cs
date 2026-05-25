namespace Xiuxian.Infrastructure.Hosting;

public enum HookConnectionStatus
{
    Unknown,
    CallbackReady,
    HookApiOnline,
    FullyConnected,
    Disconnected
}

public sealed class ConnectionState
{
    private readonly object _lock = new();
    private HookConnectionStatus _status = HookConnectionStatus.Unknown;
    private DateTimeOffset? _lastCallbackAt;
    private DateTimeOffset? _lastHookProbeAt;
    private string? _lastError;
    private long _totalCallbacks;
    private bool _tcpListening;
    private string? _tcpEndpoint;
    private string? _lastTcpClient;

    public event Action? Changed;

    public HookConnectionStatus Status
    {
        get { lock (_lock) return _status; }
    }

    public DateTimeOffset? LastCallbackAt
    {
        get { lock (_lock) return _lastCallbackAt; }
    }

    public DateTimeOffset? LastHookProbeAt
    {
        get { lock (_lock) return _lastHookProbeAt; }
    }

    public string? LastError
    {
        get { lock (_lock) return _lastError; }
    }

    public long TotalCallbacks
    {
        get { lock (_lock) return _totalCallbacks; }
    }

    public bool TcpListening
    {
        get { lock (_lock) return _tcpListening; }
    }

    public string? TcpEndpoint
    {
        get { lock (_lock) return _tcpEndpoint; }
    }

    public string? LastTcpClient
    {
        get { lock (_lock) return _lastTcpClient; }
    }

    public void SetTcpListening(bool active, string? endpoint = null)
    {
        lock (_lock)
        {
            _tcpListening = active;
            _tcpEndpoint = endpoint;
        }
        Changed?.Invoke();
    }

    public void NotifyTcpClientConnected(string remote)
    {
        lock (_lock)
        {
            _lastTcpClient = remote;
        }
        Changed?.Invoke();
    }

    public void SetStatus(HookConnectionStatus status, string? error = null)
    {
        lock (_lock)
        {
            _status = status;
            _lastError = error;
        }
        Changed?.Invoke();
    }

    public void NotifyCallbackReceived()
    {
        lock (_lock)
        {
            _lastCallbackAt = DateTimeOffset.UtcNow;
            _totalCallbacks++;
        }
        Changed?.Invoke();
    }

    public void NotifyHookProbed(bool online, string? error = null)
    {
        lock (_lock)
        {
            _lastHookProbeAt = DateTimeOffset.UtcNow;
            if (online)
            {
                _status = _lastCallbackAt.HasValue
                    ? HookConnectionStatus.FullyConnected
                    : HookConnectionStatus.HookApiOnline;
                _lastError = null;
            }
            else
            {
                _status = HookConnectionStatus.Disconnected;
                _lastError = error;
            }
        }
        Changed?.Invoke();
    }

    /// <summary>假死急救：清除回调时间戳，回到「API 在线但未收消息」状态。</summary>
    public void ResetForStaleRecovery(string? reason = null)
    {
        lock (_lock)
        {
            _lastCallbackAt = null;
            _status = HookConnectionStatus.HookApiOnline;
            _lastError = reason;
        }
        Changed?.Invoke();
    }
}
