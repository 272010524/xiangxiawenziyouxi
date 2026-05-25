using Xiuxian.WeChat.Parsing;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class HookPayloadNormalizerTests
{
    [Fact]
    public void ExtractMessageFrames_UnwrapsDataObject()
    {
        const string raw = """{"type":1,"data":{"msgType":"1","fromUserName":{"String":"123@chatroom"},"real_content":"hi"}}""";
        var frames = HookPayloadNormalizer.ExtractMessageFrames(raw);
        Assert.Single(frames);
        Assert.Contains("123@chatroom", frames[0]);
        Assert.Contains("hi", frames[0]);
    }

    [Fact]
    public void ExtractMessageFrames_ExpandsPersonalSendList()
    {
        const string raw = """
            {"account_wxid":"wxid_me","list":[{"content":"1","toUserName":{"String":"123@chatroom"},"type":1,"clientMsgId":99}]}
            """;
        var frames = HookPayloadNormalizer.ExtractMessageFrames(raw);
        Assert.Single(frames);
        Assert.Contains("123@chatroom", frames[0]);
        Assert.Contains("1", frames[0]);
        Assert.Contains("wxid_me", frames[0]);
    }

    [Fact]
    public void ExtractMessageFrames_SplitsJsonArray()
    {
        const string raw = """[{"msgType":"1"},{"msgType":"2"}]""";
        var frames = HookPayloadNormalizer.ExtractMessageFrames(raw);
        Assert.Equal(2, frames.Count);
    }
}
