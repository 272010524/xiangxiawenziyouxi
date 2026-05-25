using Xunit;
using Xiuxian.Infrastructure.Security;

namespace Xiuxian.Game.Tests;

public sealed class LoopbackUrlEnforcerTests
{
    [Theory]
    [InlineData("http://0.0.0.0:5000", "http://127.0.0.1:5000")]
    [InlineData("http://*:5000", "http://127.0.0.1:5000")]
    [InlineData("http://+:5000", "http://127.0.0.1:5000")]
    [InlineData("http://127.0.0.1:5000", "http://127.0.0.1:5000")]
    [InlineData("http://localhost:5000", "http://localhost:5000")]
    public void EnforceListenUrl_BlocksDangerousHosts(string input, string expected) =>
        Assert.Equal(expected, LoopbackUrlEnforcer.EnforceListenUrl(input));

    [Fact]
    public void IsDangerousOrNonLoopbackHost_DetectsWildcard() =>
        Assert.True(LoopbackUrlEnforcer.IsDangerousOrNonLoopbackHost("0.0.0.0"));
}
