using Xiuxian.WeChat.Inbound;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class HookTcpInboundRoleResolverTests
{
    [Fact]
    public void Resolve_UnusedHighPort_CanListen()
    {
        var port = 59123;
        Assert.Equal(HookTcpInboundRole.Listen, HookTcpInboundRoleResolver.Resolve("127.0.0.1", port, false));
    }
}
