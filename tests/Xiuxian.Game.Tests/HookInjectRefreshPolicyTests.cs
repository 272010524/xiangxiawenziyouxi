using Xunit;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Hosting;

namespace Xiuxian.Game.Tests;

public sealed class HookInjectRefreshPolicyTests
{
    [Fact]
    public void ShouldReconnectSession_WhenAutoRefreshInjectTrue()
    {
        var opts = new HookOptions { AutoRefreshInject = true, AutoStartInject = false };
        Assert.True(HookInjectRefreshPolicy.ShouldReconnectSession(opts));
        Assert.False(HookInjectRefreshPolicy.ShouldLaunchInjectExe(opts));
    }

    [Fact]
    public void ShouldLaunchInjectExe_OnlyWhenAutoStartInjectTrue()
    {
        var opts = new HookOptions { AutoRefreshInject = true, AutoStartInject = true };
        Assert.True(HookInjectRefreshPolicy.ShouldReconnectSession(opts));
        Assert.True(HookInjectRefreshPolicy.ShouldLaunchInjectExe(opts));
    }

    [Fact]
    public void ShouldNotReconnect_WhenBothFalse()
    {
        var opts = new HookOptions { AutoRefreshInject = false, AutoStartInject = false };
        Assert.False(HookInjectRefreshPolicy.ShouldReconnectSession(opts));
        Assert.False(HookInjectRefreshPolicy.ShouldLaunchInjectExe(opts));
    }
}
