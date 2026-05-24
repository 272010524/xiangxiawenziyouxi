using System.Text.Json.Serialization;

namespace Xiuxian.WeChat.Models;

/// <summary>Hook 回调 JSON 的宽松模型（字段名与文档一致）。</summary>
public sealed class HookMessageDto
{
    [JsonPropertyName("msgType")]
    public string? MsgType { get; set; }

    [JsonPropertyName("newMsgId")]
    public string? NewMsgId { get; set; }

    [JsonPropertyName("msgId")]
    public string? MsgId { get; set; }

    [JsonPropertyName("real_content")]
    public string? RealContent { get; set; }

    [JsonPropertyName("sender_nick")]
    public string? SenderNick { get; set; }

    [JsonPropertyName("messageType")]
    public string? MessageType { get; set; }

    [JsonPropertyName("from")]
    public string? From { get; set; }

    [JsonPropertyName("content")]
    public StringWrapper? Content { get; set; }

    [JsonPropertyName("fromUserName")]
    public StringWrapper? FromUserName { get; set; }

    [JsonPropertyName("toUserName")]
    public StringWrapper? ToUserName { get; set; }

    [JsonPropertyName("member_info")]
    public MemberInfoDto? MemberInfo { get; set; }

    public sealed class StringWrapper
    {
        [JsonPropertyName("String")]
        public string? String { get; set; }
    }

    public sealed class MemberInfoDto
    {
        [JsonPropertyName("userName")]
        public string? UserName { get; set; }

        [JsonPropertyName("nickName")]
        public string? NickName { get; set; }
    }
}
