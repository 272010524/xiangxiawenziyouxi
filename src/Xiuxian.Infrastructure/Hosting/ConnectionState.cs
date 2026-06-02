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
    private DateTimeOffset _lastChangedAt = DateTimeOffset.MinValue;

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
        var changed = false;
        lock (_lock)
        {
            changed = _tcpListening != active || _tcpEndpoint != endpoint;
            _tcpListening = active;
            _tcpEndpoint = endpoint;
            if (!active)
                _lastTcpClient = null;
        }
        RefreshPassiveStatus(forceNotify: changed);
    }

    public void NotifyTcpClientConnected(string remote)
    {
        var changed = false;
        lock (_lock)
        {
            changed = _lastTcpClient != remote;
            _lastTcpClient = remote;
        }
        RefreshPassiveStatus(forceNotify: changed);
    }

    public void NotifyTcpClientDisconnected()
    {
        var changed = false;
        lock (_lock)
        {
            changed = _lastTcpClient is not null;
            _lastTcpClient = null;
        }
        RefreshPassiveStatus(forceNotify: changed);
    }

    public void SetStatus(HookConnectionStatus status, string? error = null)
    {
        var changed = false;
        lock (_lock)
        {
            changed = _status != status || _lastError != error;
            _status = status;
            _lastError = error;
        }
        if (changed)
            PublishChanged();
    }

    public void NotifyCallbackReceived()
    {
        lock (_lock)
        {
            _lastCallbackAt = DateTimeOffset.UtcNow;
            _totalCallbacks++;
        }
        RefreshPassiveStatus(throttleCallbacks: true);
    }

    /// <summary>不探测 Hook API，仅根据 TCP 连接与回调推断状态（供 UI 显示）。</summary>
    public void RefreshPassiveStatus(bool forceNotify = false, bool throttleCallbacks = false)
    {
        var changed = forceNotify;
        lock (_lock)
        {
            var oldStatus = _status;
            var oldError = _lastError;
            var now = DateTimeOffset.UtcNow;
            if (_lastCallbackAt.HasValue &&
                now - _lastCallbackAt.Value < TimeSpan.FromMinutes(10))
            {
                _status = HookConnectionStatus.FullyConnected;
                _lastError = null;
            }
            else if (_tcpListening && !string.IsNullOrEmpty(_lastTcpClient))
            {
                _status = HookConnectionStatus.HookApiOnline;
                _lastError = null;
            }
            else if (_tcpListening)
            {
                _status = HookConnectionStatus.CallbackReady;
            }

            changed |= _status != oldStatus || _lastError != oldError;
        }

        if (changed || !throttleCallbacks)
            PublishChanged();
        else
            PublishChangedThrottled(TimeSpan.FromSeconds(1));
    }

    public void NotifyHookProbed(bool online, string? error = null)
    {
        var changed = false;
        lock (_lock)
        {
            var oldStatus = _status;
            var oldError = _lastError;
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
            changed = _status != oldStatus || _lastError != oldError;
        }
        if (changed)
            PublishChanged();
    }

    /// <summary>假死急救：清除回调时间戳，回到「API 在线但未收消息」状态。</summary>
    public void ResetForStaleRecovery(string? reason = null)
    {
        var changed = false;
        lock (_lock)
        {
            changed = _lastCallbackAt is not null ||
                      _status != HookConnectionStatus.HookApiOnline ||
                      _lastError != reason;
            _lastCallbackAt = null;
            _status = HookConnectionStatus.HookApiOnline;
            _lastError = reason;
        }
        if (changed)
            PublishChanged();
    }

    private void PublishChanged()
    {
        lock (_lock)
            _lastChangedAt = DateTimeOffset.UtcNow;
        Changed?.Invoke();
    }

    private void PublishChangedThrottled(TimeSpan interval)
    {
        var shouldPublish = false;
        lock (_lock)
        {
            var now = DateTimeOffset.UtcNow;
            if (now - _lastChangedAt >= interval)
            {
                _lastChangedAt = now;
                shouldPublish = true;
            }
        }

        if (shouldPublish)
            Changed?.Invoke();
    }
}
