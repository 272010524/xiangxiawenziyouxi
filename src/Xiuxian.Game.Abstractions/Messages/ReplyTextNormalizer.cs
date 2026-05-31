namespace Xiuxian.Game.Abstractions.Messages;

/// <summary>清理 Handler 历史遗留的正文行首 @ 提及，避免与发送层重复。</summary>
public static class ReplyTextNormalizer
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var t = text.Trim();
        t = StripLeadingAtMentionLines(t);
        return t.Trim();
    }

    private static string StripLeadingAtMentionLines(string text)
    {
        while (true)
        {
            if (string.IsNullOrEmpty(text) || !text.StartsWith('@'))
                return text;

            var nl = text.IndexOf('\n');
            if (nl >= 0)
            {
                var firstLine = text[..nl].TrimEnd();
                if (!IsStandaloneAtMentionLine(firstLine))
                    return text;
                text = text[(nl + 1)..].TrimStart();
                continue;
            }

            if (IsStandaloneAtMentionLine(text.Trim()))
                return string.Empty;

            return text;
        }
    }

    /// <summary>整行仅为 @昵称 / @我（可含尾部空白），不含正文。</summary>
    private static bool IsStandaloneAtMentionLine(string line)
    {
        line = line.Trim();
        if (line.Length <= 1 || !line.StartsWith('@'))
            return false;
        if (line.StartsWith("【"))
            return false;

        var body = line[1..].Trim();
        if (body.Length == 0)
            return true;

        var space = body.IndexOf(' ');
        return space < 0 || body[(space + 1)..].Trim().Length == 0;
    }
}
