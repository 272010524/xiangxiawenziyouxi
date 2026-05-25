using System.Text;
using Xiuxian.WeChat.Inbound;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class HookJsonFrameExtractorTests
{
    [Fact]
    public void ExtractFrames_HttpPutEnvelope_ParsesJson()
    {
        var json = """{"msgType":"1","fromUserName":{"String":"a@chatroom"},"real_content":"hi"}""";
        var raw = $"PUT /主动推送的群聊消息\r\n\r\n{json}";
        var buffer = new List<byte>(Encoding.UTF8.GetBytes(raw));
        var frames = HookJsonFrameExtractor.ExtractFrames(buffer);
        Assert.Single(frames);
        Assert.Contains("msgType", frames[0]);
    }

    [Fact]
    public void ExtractFrames_LengthPrefixLittleEndian_ParsesJson()
    {
        var json = """{"msgType":1}""";
        var payload = Encoding.UTF8.GetBytes(json);
        var buffer = new List<byte>();
        buffer.AddRange(BitConverter.GetBytes(payload.Length));
        buffer.AddRange(payload);
        var frames = HookJsonFrameExtractor.ExtractFrames(buffer);
        Assert.Single(frames);
    }

    [Fact]
    public void ExtractFrames_InvalidLengthPrefix_DoesNotConsumeJson()
    {
        var json = """{"ok":true}""";
        var buffer = new List<byte>([0x50, 0x55, 0x54, 0x20]);
        buffer.AddRange(Encoding.UTF8.GetBytes(json));
        var frames = HookJsonFrameExtractor.ExtractFrames(buffer);
        Assert.Single(frames);
        Assert.Contains("ok", frames[0]);
    }
}
