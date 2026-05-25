using Xunit;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.WeChat.Parsing;

namespace Xiuxian.Game.Tests;

public sealed class HookSelfMessageFilterTests
{
    [Fact]
    public void ShouldDrop_WhenFilterEnabledAndSenderMatchesSelfWxId()
    {
        var opts = new HookOptions { FilterSelfMessages = true, SelfWxId = "wxid_bot" };
        const string frame = """
            {"msgType":"1","fromUserName":{"String":"123@chatroom"},"member_info":{"userName":"wxid_bot"},"real_content":"【菜单】"}
            """;

        Assert.True(HookSelfMessageFilter.ShouldDrop(frame, opts, null));
    }

    [Fact]
    public void ShouldDrop_PersonalSendCallbackPath()
    {
        var opts = new HookOptions { FilterSelfMessages = true };
        Assert.True(HookSelfMessageFilter.ShouldDrop("{}", opts, "/个人发送文本消息回调"));
    }

    [Fact]
    public void ShouldNotDrop_WhenFilterDisabled()
    {
        var opts = new HookOptions { FilterSelfMessages = false, SelfWxId = "wxid_bot" };
        const string frame = """
            {"msgType":"1","fromUserName":{"String":"123@chatroom"},"member_info":{"userName":"wxid_bot"},"real_content":"hi"}
            """;

        Assert.False(HookSelfMessageFilter.ShouldDrop(frame, opts, null));
    }
}
