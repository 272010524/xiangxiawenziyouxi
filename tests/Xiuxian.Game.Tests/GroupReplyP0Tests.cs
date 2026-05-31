using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Commands;
using Xiuxian.Game.Core.Battlefield;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class GroupReplyP0Tests
{
    private static InboundMessage GroupMessage(string nick = "一抹淡枫", string wxId = "wxid_test") =>
        new()
        {
            MessageId = "test-msg",
            ChatId = "57794682481@chatroom",
            SenderWxId = wxId,
            SenderNick = nick,
            Text = "跑环",
            IsGroup = true
        };

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n")]
    public void ReplyTextNormalizer_Blank_ReturnsEmpty(string? input)
    {
        Assert.Equal(string.Empty, ReplyTextNormalizer.Normalize(input));
    }

    [Fact]
    public void ReplyTextNormalizer_StripsLeadingAtLine()
    {
        const string input = "@温柔\n🌿采集获得魂婴果×2";
        Assert.Equal("🌿采集获得魂婴果×2", ReplyTextNormalizer.Normalize(input));
    }

    [Fact]
    public void ReplyTextNormalizer_StripsMultipleLeadingAtLines()
    {
        const string input = "@一抹淡枫\n@温柔\n=====战场=====";
        Assert.Equal("=====战场=====", ReplyTextNormalizer.Normalize(input));
    }

    [Fact]
    public void ReplyTextNormalizer_PreservesBodyWithoutLeadingAt()
    {
        const string input = "🌿采集获得魂婴果×2";
        Assert.Equal(input, ReplyTextNormalizer.Normalize(input));
    }

    [Fact]
    public void ReplyTextNormalizer_StandaloneAtLine_BecomesEmpty()
    {
        Assert.Equal(string.Empty, ReplyTextNormalizer.Normalize("@一抹淡枫"));
        Assert.Equal(string.Empty, ReplyTextNormalizer.Normalize("@我"));
    }

    [Fact]
    public void ForPlayer_Group_DoesNotSetAtWxIds()
    {
        var msg = OutboundReplyBuilder.ForPlayer(GroupMessage(), "=====战场=====");
        Assert.NotNull(msg.AtWxIds);
        Assert.Empty(msg.AtWxIds);
        Assert.DoesNotContain("@", msg.Text);
        Assert.Equal("=====战场=====", msg.Text);
    }

    [Fact]
    public void ForPlayer_StripsHandlerEmbeddedAt_AndDoesNotPrefix()
    {
        var msg = OutboundReplyBuilder.ForPlayer(GroupMessage(), "@温柔\n🌿采集获得魂婴果×2");
        Assert.Empty(msg.AtWxIds!);
        Assert.Equal("🌿采集获得魂婴果×2", msg.Text);
        Assert.Equal("/api/send_text_msg", OutboundSendMode.ResolvePath(msg));
    }

    [Fact]
    public void ForPlayer_EmptyAfterNormalize_StillEmptyText()
    {
        var msg = OutboundReplyBuilder.ForPlayer(GroupMessage(), "@一抹淡枫");
        Assert.Empty(msg.AtWxIds!);
        Assert.Equal(string.Empty, msg.Text);
    }

    [Fact]
    public void WithExplicitAt_UsesSendAtTextPath()
    {
        var msg = OutboundReplyBuilder.WithExplicitAt("g@chatroom", "提醒", "wxid_a");
        Assert.Single(msg.AtWxIds!);
        Assert.Equal("/api/send_at_text", OutboundSendMode.ResolvePath(msg));
    }

    [Fact]
    public void MenuAlias_征伐战场_MapsTo战场()
    {
        Assert.True(MenuCommandAliases.Map.TryGetValue("征伐战场", out var name));
        Assert.Equal("战场", name);
    }

    [Fact]
    public void MenuAlias_战场主页_MapsTo战场()
    {
        Assert.True(MenuCommandAliases.Map.TryGetValue("战场主页", out var name));
        Assert.Equal("战场", name);
    }

    [Theory]
    [InlineData("征伐战场")]
    [InlineData("菜单很多没对齐，格式也没对")]
    [InlineData("昆仑山")]
    [InlineData("跑环")]
    public void Parser_CommonMenuText_IsRejected(string input)
    {
        Assert.False(BattlefieldCombatActionParser.TryParse(input, out _));
    }

    [Fact]
    public void Parser_攻击A_IsRejected()
    {
        Assert.False(BattlefieldCombatActionParser.TryParse("攻击A", out _));
    }

    [Theory]
    [InlineData("A")]
    [InlineData("BOSS#A")]
    [InlineData("@机器人A")]
    [InlineData("A#2")]
    [InlineData("烈火术#2")]
    public void Parser_CombatTokens_StillAccepted(string input)
    {
        Assert.True(BattlefieldCombatActionParser.TryParse(input, out _));
    }

    [Fact]
    public async Task FakeSender_TracksSendMode_ForPlainReply()
    {
        var sender = new FakeWeChatSender();
        var msg = OutboundReplyBuilder.ForPlayer(GroupMessage(), "正文");
        await sender.SendAsync(msg);
        Assert.Single(sender.Sent);
        Assert.Equal("/api/send_text_msg", sender.Sent[0].SendPath);
        Assert.Empty(sender.Sent[0].Message.AtWxIds!);
    }

    [Fact]
    public async Task FakeSender_DoesNotRecordEmptyTextSend()
    {
        var sender = new FakeWeChatSender();
        await sender.SendAsync(new OutboundMessage
        {
            ChatId = "g@chatroom",
            Text = "   ",
            AtWxIds = Array.Empty<string>()
        });
        Assert.Empty(sender.Sent);
    }
}

internal static class OutboundSendMode
{
    public static string ResolvePath(OutboundMessage message) =>
        message.AtWxIds is { Count: > 0 } &&
        message.ChatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase)
            ? "/api/send_at_text"
            : "/api/send_text_msg";
}
