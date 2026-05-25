namespace Xiuxian.Infrastructure.Hosting;

/// <summary>当前 TCP 入站实际监听端口（61108 被占时可能降为备用端口）。</summary>
public sealed class HookTcpListenState
{
    private readonly object _lock = new();
    private int _activePort;
    private bool _usingFallback;
    private bool _fallbackAnnounced;

    public int ActivePort
    {
        get { lock (_lock) return _activePort; }
    }

    public bool UsingFallback
    {
        get { lock (_lock) return _usingFallback; }
    }

    public void SetPrimary(int port)
    {
        lock (_lock)
        {
            _activePort = port;
            _usingFallback = false;
        }
    }

    /// <returns>是否首次切换到备用端口（用于一次性提示用户重新 inject）。</returns>
    public bool TrySetFallback(int port)
    {
        lock (_lock)
        {
            _activePort = port;
            _usingFallback = true;
            if (_fallbackAnnounced) return false;
            _fallbackAnnounced = true;
            return true;
        }
    }
}
