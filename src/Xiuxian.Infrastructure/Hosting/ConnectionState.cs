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
        lock (_lock) _lastCallbackAt = DateTimeOffset.UtcNow;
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
}
