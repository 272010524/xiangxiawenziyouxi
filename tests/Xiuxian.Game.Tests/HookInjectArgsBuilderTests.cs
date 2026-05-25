using Xiuxian.Infrastructure.Configuration;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class HookInjectArgsBuilderTests
{
    [Fact]
    public void Build_HttpCallbackUrl_DefaultIsBaseWithoutRecvPath()
    {
        var json = HookInjectArgsBuilder.Build(new HookOptions
        {
            CallbackListenUrl = "http://127.0.0.1:5000",
            RecvMsgPath = "/api/recvMsg",
            ReceiveMode = HookReceiveModes.Tcp,
            TcpPort = 61108,
            HookApiBaseUrl = "http://127.0.0.1:19088"
        });
        Assert.Contains("\"http_callback_url\":\"http://127.0.0.1:5000\"", json);
        Assert.DoesNotContain("/api/recvMsg", json);
    }

    [Fact]
    public void Build_HttpCallbackUrl_CanIncludeRecvPathWhenConfigured()
    {
        var json = HookInjectArgsBuilder.Build(new HookOptions
        {
            CallbackListenUrl = "http://127.0.0.1:5000",
            RecvMsgPath = "/api/recvMsg",
            HttpCallbackIncludeRecvPath = true,
            ReceiveMode = HookReceiveModes.Tcp
        });
        Assert.Contains("\"http_callback_url\":\"http://127.0.0.1:5000/api/recvMsg\"", json);
        Assert.Contains("\"tcp_port\":61108", json);
        Assert.Contains("\"http_server_port\":19088", json);
        Assert.Contains("\"recivemode\":\"tcp\"", json);
    }

    [Fact]
    public void AlignReceiveMode_WhenInjectTcpButConfigHttp_FixesToBoth()
    {
        var opts = new HookOptions
        {
            ReceiveMode = HookReceiveModes.Http,
            InjectJsonArgs = """{"recivemode":"tcp","tcp_port":61108}"""
        };
        HookInjectArgsBuilder.AlignReceiveModeWithInjectArgs(opts);
        Assert.Equal(HookReceiveModes.Both, opts.ReceiveMode);
    }

    [Fact]
    public void Build_ActiveTcpPortOverride_UsesFallbackPort()
    {
        var json = HookInjectArgsBuilder.Build(new HookOptions
        {
            ReceiveMode = HookReceiveModes.Tcp,
            TcpPort = 61108
        }, activeTcpPort: 61109);
        Assert.Contains("\"tcp_port\":61109", json);
    }

    [Fact]
    public void EnablesTcpInbound_TcpAndBoth_True()
    {
        Assert.True(HookReceiveModes.EnablesTcpInbound("tcp"));
        Assert.True(HookReceiveModes.EnablesTcpInbound("both"));
        Assert.True(HookReceiveModes.EnablesTcpInbound("tcp"));
        Assert.False(HookReceiveModes.EnablesTcpInbound("http"));
    }
}
