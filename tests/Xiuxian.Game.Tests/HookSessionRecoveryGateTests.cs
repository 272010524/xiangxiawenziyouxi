using Xiuxian.Infrastructure.Hosting;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class HookSessionRecoveryGateTests
{
    [Fact]
    public void IsOrphanInbound_WhenApiOnlineAndNoTcpClient_ReturnsTrue()
    {
        var state = new ConnectionState();
        state.SetTcpListening(true, "listen 127.0.0.1:61108");
        state.NotifyHookProbed(true);

        Assert.True(HookSessionRecoveryGate.IsOrphanInbound(state, hookApiOnline: true, needsTcpInbound: true));
    }

    [Fact]
    public void IsOrphanInbound_WhenTcpConnected_ReturnsFalse()
    {
        var state = new ConnectionState();
        state.SetTcpListening(true);
        state.NotifyTcpClientConnected("127.0.0.1:12345");
        state.NotifyHookProbed(true);

        Assert.False(HookSessionRecoveryGate.IsOrphanInbound(state, hookApiOnline: true, needsTcpInbound: true));
    }

    [Fact]
    public void IsInboundReady_WhenCallbackReceived_ReturnsTrue()
    {
        var state = new ConnectionState();
        state.NotifyCallbackReceived();

        Assert.True(HookSessionRecoveryGate.IsInboundReady(state));
    }
}
