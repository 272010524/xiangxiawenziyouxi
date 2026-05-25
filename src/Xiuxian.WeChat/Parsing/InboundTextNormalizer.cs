using System.Text.RegularExpressions;
using Xiuxian.Game.Abstractions.Messages;

namespace Xiuxian.WeChat.Parsing;

public static partial class InboundTextNormalizer
{
    private static readonly Regex GroupSenderPrefix = new(@"^[\w\-@]+:\s*", RegexOptions.Compiled);

    /// <summary>去掉群消息发送者前缀与行首 @ 提及，供指令/战斗解析。</summary>
    public static string NormalizeForCommand(InboundMessage message)
    {
        var t = message.Text.Trim();
        t = GroupSenderPrefix.Replace(t, "");
        t = StripLeadingAtLines(t);
        return t.Trim();
    }

    /// <summary>是否像 @机器人 后的即时战斗输入（A / 技能名）。</summary>
    public static bool LooksLikeCombatInput(string normalized, string? botAtKeyword)
    {
        if (string.IsNullOrWhiteSpace(normalized)) return false;
        var t = normalized.Trim();
        if (t.Equals("A", StringComparison.OrdinalIgnoreCase) ||
            t.Equals("a", StringComparison.OrdinalIgnoreCase) ||
            t.Equals("普攻", StringComparison.OrdinalIgnoreCase))
            return true;

        if (!string.IsNullOrEmpty(botAtKeyword) &&
            t.StartsWith("@" + botAtKeyword, StringComparison.OrdinalIgnoreCase))
        {
            t = t[(botAtKeyword.Length + 1)..].Trim();
            return LooksLikeCombatInput(t, null);
        }

        if (t.StartsWith('@'))
        {
            var sp = t.IndexOf(' ');
            if (sp > 0)
                t = t[(sp + 1)..].Trim();
            else
                return t.Length <= 8;
        }

        if (t.StartsWith("boss#", StringComparison.OrdinalIgnoreCase))
        {
            var skill = t["boss#".Length..].Trim();
            return skill.Length is > 0 and <= 16;
        }

        if (TryParseArenaAt(normalized, out _, out var act) && !string.IsNullOrEmpty(act))
            return act.Length is > 0 and <= 16;

        return t.Length is > 0 and <= 16 && !t.StartsWith('【');
    }

    /// <summary>比武场 @昵称 [A/技能]。</summary>
    public static bool TryParseArenaAt(string normalized, out string targetNick, out string? action)
    {
        targetNick = "";
        action = null;
        var t = normalized.Trim();
        if (!t.StartsWith('@')) return false;
        var body = t[1..].Trim();
        if (body.Length == 0) return false;
        var sp = body.IndexOf(' ');
        if (sp < 0)
        {
            targetNick = body;
            return true;
        }
        targetNick = body[..sp].Trim();
        action = body[(sp + 1)..].Trim();
        return targetNick.Length > 0;
    }

    /// <summary>boss#A / boss#技能名 → 战斗输入。</summary>
    public static string? ExtractBossCombatInput(string normalized)
    {
        var t = normalized.Trim();
        if (!t.StartsWith("boss#", StringComparison.OrdinalIgnoreCase)) return null;
        return t["boss#".Length..].Trim();
    }

    private static string StripLeadingAtLines(string text)
    {
        while (true)
        {
            text = text.TrimStart();
            if (!text.StartsWith('@')) break;
            var nl = text.IndexOf('\n');
            if (nl < 0)
            {
                var sp = text.IndexOf(' ');
                text = sp > 0 ? text[(sp + 1)..] : "";
                break;
            }
            text = text[(nl + 1)..];
        }
        return text;
    }
}
