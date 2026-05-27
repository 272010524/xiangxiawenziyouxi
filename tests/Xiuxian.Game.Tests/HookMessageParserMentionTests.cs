using Xiuxian.WeChat.Parsing;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class HookMessageParserMentionTests
{
    [Fact]
    public void TryParse_GroupAtPayload_CapturesMentionedWxIdAndName()
    {
        const string raw = """
            {
              "msgType":"1",
              "fromUserName":{"String":"123@chatroom"},
              "member_info":{"userName":"wxid_sender","nickName":"发起人"},
              "real_content":"@库 请求结缘",
              "atUserList":["wxid_target"]
            }
            """;

        var msg = HookMessageParser.TryParse(raw);

        Assert.NotNull(msg);
        Assert.Equal("wxid_sender", msg!.SenderWxId);
        Assert.Contains("wxid_target", msg.MentionedWxIds);
        Assert.Contains("库", msg.MentionedNames);
    }

    [Fact]
    public void TryParse_CommaSeparatedAtWxIds_CapturesAllMentionedWxIds()
    {
        const string raw = """
            {
              "msgType":"1",
              "fromUserName":{"String":"123@chatroom"},
              "member_info":{"userName":"wxid_sender","nickName":"发起人"},
              "real_content":"@甲 @乙 施肥",
              "atWxIds":"wxid_a,wxid_b"
            }
            """;

        var msg = HookMessageParser.TryParse(raw);

        Assert.NotNull(msg);
        Assert.Contains("wxid_a", msg!.MentionedWxIds);
        Assert.Contains("wxid_b", msg.MentionedWxIds);
        Assert.Equal(["甲", "乙"], msg.MentionedNames);
    }
}
