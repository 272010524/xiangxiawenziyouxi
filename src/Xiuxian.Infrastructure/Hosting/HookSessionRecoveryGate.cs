namespace Xiuxian.Infrastructure.Hosting;

/// <summary>判断 Hook 入站是否处于「API 在线但本程序未收到 TCP/回调」的孤儿态。</summary>
public static class HookSessionRecoveryGate
{
    public static bool IsOrphanInbound(ConnectionState state, bool hookApiOnline, bool needsTcpInbound)
    {
        if (!hookApiOnline)
            return false;

        if (needsTcpInbound)
        {
            if (!state.TcpListening || !string.IsNullOrEmpty(state.LastTcpClient))
                return false;
        }

        if (state.TotalCallbacks > 0)
            return false;

        return state.Status is HookConnectionStatus.HookApiOnline
            or HookConnectionStatus.CallbackReady
            or HookConnectionStatus.Unknown;
    }

    public static bool IsInboundReady(ConnectionState state) =>
        !string.IsNullOrEmpty(state.LastTcpClient) || state.TotalCallbacks > 0;
}
